#Requires -Version 7.0
<#
.SYNOPSIS
Azure共有デモのSQLite永続化に必要な配置構成をローカルで検証します。
.PARAMETER BicepPath
snapshotをサポートするBicep CLIの実行ファイル。省略時はAzure CLIのBicepインストール先を使用します。
.NOTES
架空のサブスクリプションとイメージを使い、Azureへ接続せずBicepの予測リソースを照合します。
#>
param([string]$BicepPath)

$ErrorActionPreference = 'Stop'
if (-not $BicepPath) {
    $azureConfig = $env:AZURE_CONFIG_DIR ? $env:AZURE_CONFIG_DIR : (Join-Path ([Environment]::GetFolderPath('UserProfile')) '.azure')
    $BicepPath = Join-Path $azureConfig ($IsWindows ? 'bin/bicep.exe' : 'bin/bicep')
}

<#
.SYNOPSIS
公開デモの構成データで基盤・アプリ両方のBicepを評価します。
.PARAMETER Directory
実テンプレート、構成データと一時パラメーターファイルの配置先。
.PARAMETER Config
公開デモの構成データ。
.PARAMETER Template
評価するBicepテンプレートのベース名。
.PARAMETER DeploymentName
評価に使用する配備名。
.PARAMETER AdditionalParameters
テスト用に固定したイメージ等の追加のBicepパラメーター定義。
.OUTPUTS
予測リソースとARM出力の値を含むsnapshotオブジェクト。
.NOTES
リソースは作成せず、listKeys等の実行時の値はARM式のまま保持します。
#>
function Get-DeploymentSnapshot([string]$Directory, $Config, [string]$Template, [string]$DeploymentName, [string]$AdditionalParameters = '') {
    $parameters = Join-Path $Directory "$Template.bicepparam"
    @"
using './$Template.bicep'
param config = loadJsonContent('./demo.json')
$AdditionalParameters
"@ | Set-Content -LiteralPath $parameters

    $diagnostics = & $BicepPath snapshot $parameters --mode overwrite --tenant-id 00000000-0000-0000-0000-000000000000 --subscription-id 00000000-0000-0000-0000-000000000000 --resource-group fixture-rg --location $Config.location --deployment-name $DeploymentName 2>&1
    if ($LASTEXITCODE -ne 0) {
        $codes = @([regex]::Matches(($diagnostics -join "`n"), '\bBCP\d{3}\b') | ForEach-Object Value | Select-Object -Unique)
        $category = if ($codes.Count) { $codes -join ', ' } else { 'CLIまたは評価エラー（診断コードなし）' }
        throw "$Template のBicep snapshotに失敗しました (exit $LASTEXITCODE; $category)。"
    }
    Get-Content -LiteralPath (Join-Path $Directory "$Template.snapshot.json") -Raw | ConvertFrom-Json
}

<#
.SYNOPSIS
実際に配備するデモ構成を一時領域で評価します。
.OUTPUTS
構成データ、基盤とアプリのsnapshot。
.NOTES
使用したファイルは成否にかかわらず削除します。
#>
function Arrange-AzurePersistence {
    $source = Join-Path $PSScriptRoot '../../infra/azure'
    $config = Get-Content -LiteralPath (Join-Path $source 'demo.json') -Raw | ConvertFrom-Json
    $directory = [IO.Directory]::CreateTempSubdirectory('kizamu-azure-persistence-')
    try {
        Get-ChildItem -LiteralPath $source -Filter '*.bicep' -File | Copy-Item -Destination $directory.FullName
        Copy-Item -LiteralPath (Join-Path $source 'demo.json') -Destination $directory.FullName
        $foundation = Get-DeploymentSnapshot $directory.FullName $config 'foundation' 'fixture-first'
        $redeployedFoundation = Get-DeploymentSnapshot $directory.FullName $config 'foundation' 'fixture-second'
        $apps = Get-DeploymentSnapshot $directory.FullName $config 'apps' 'fixture-first' @'
param images = {
  aspnetApi: 'fixture.example.invalid/aspnet:latest'
  nodeApi: 'fixture.example.invalid/node:latest'
  blazor: 'fixture.example.invalid/blazor:latest'
  react: 'fixture.example.invalid/react:latest'
}
param googleClientId = 'fixture.apps.googleusercontent.com'
'@
        $redeployedApps = Get-DeploymentSnapshot $directory.FullName $config 'apps' 'fixture-second' @'
param images = {
  aspnetApi: 'fixture.example.invalid/aspnet:second'
  nodeApi: 'fixture.example.invalid/node:second'
  blazor: 'fixture.example.invalid/blazor:second'
  react: 'fixture.example.invalid/react:second'
}
param googleClientId = 'fixture.apps.googleusercontent.com'
'@
        @{
            RedeployedFoundation = $redeployedFoundation
            RedeployedApps = $redeployedApps
            Config = $config
            Foundation = $foundation
            Apps = $apps
        }
    } finally {
        Get-ChildItem -LiteralPath $directory.FullName -File | ForEach-Object { [IO.File]::Delete($_.FullName) }
        $directory.Delete()
    }
}

<#
.SYNOPSIS
一つのAPIが専用のSMB共有をSQLiteの保存先として利用できる配備構成を検証します。
.PARAMETER App
予測されたAPIのContainer Appリソース。
.PARAMETER Foundation
基盤の予測リソース。
.PARAMETER ContainerImage
検証対象のAPIコンテナに与えたテスト用イメージ。
.PARAMETER ConnectionVariable
SQLiteファイルの保存先の指定に使うAPIの環境変数名。
.PARAMETER Uid
公式ベースイメージの実行ユーザーのUID。
.PARAMETER Dockerfile
APIのDockerfileのリポジトリ相対パス。
.PARAMETER ExpectedUser
Dockerfileに指定される実行ユーザー。
.OUTPUTS
ShareId（クラウドファイル共有のリソースID）とDatabaseFileName（共有直下のSQLiteファイル名）を持つオブジェクト。
.NOTES
共有の読み書き、マウント、ファイルパス、SQLiteのロック、単一リビジョンまたは最大レプリカ数に関する条件を満たさない場合は例外とします。
#>
function Assert-ApiPersistence($App, $Foundation, [string]$ContainerImage, [string]$ConnectionVariable, [int]$Uid, [string]$Dockerfile, [string]$ExpectedUser) {
    $template = $App.properties.template
    $container = @($template.containers | Where-Object { $_.image -ceq $ContainerImage })
    if ($container.Count -ne 1) { throw "$($App.name) のAPIコンテナが一意ではありません。" }
    $database = @($container[0].env | Where-Object { $_.name -ceq $ConnectionVariable })
    if ($database.Count -ne 1 -or -not $database[0].value) {
        throw "$($App.name) のSQLite保存先が設定されていません。"
    }
    $databasePath = [string]$database[0].value
    if ($ConnectionVariable -ceq 'ConnectionStrings__Kizamu') {
        $connection = [Data.Common.DbConnectionStringBuilder]::new()
        $connection.psbase.ConnectionString = $databasePath
        $databasePath = [string]$connection['Data Source']
    }
    $mount = @($container[0].volumeMounts | Where-Object {
        $root = ([string]$_.mountPath).TrimEnd('/')
        $root -cmatch '^/(?:[^/.][^/]*/)*[^/.][^/]*$' -and
        $databasePath.StartsWith("$root/", [StringComparison]::Ordinal) -and
        $databasePath.Substring($root.Length + 1) -cmatch '^(?!\.{1,2}$)[^/\\?]+$'
    })
    if ($mount.Count -ne 1 -or $mount[0].readOnly -eq $true) { throw "$($App.name) のSQLiteファイルは書き込み可能なマウントルート直下にありません。" }
    $volumes = @($template.volumes | Where-Object { $_.name -ceq $mount[0].volumeName -and $_.storageType -ceq 'AzureFile' })
    if ($volumes.Count -ne 1) { throw "$($App.name) のSQLite保存先にAzure Filesがありません。" }
    $volume = $volumes[0]
    $options = @{}
    $mountOptions = ($volume.mountOptions -join ',') -split '[,\s]+' | Where-Object { $_ }
    foreach ($option in $mountOptions) {
        $parts = $option -split '=', 2
        if ($options.ContainsKey($parts[0])) { throw "$($App.name) のマウント設定に重複があります。" }
        $options[$parts[0]] = if ($parts.Count -eq 2) { $parts[1] } else { '' }
    }
    if ($options.ContainsKey('ro')) { throw "$($App.name) のAzure Filesは読み取り専用です。" }
    if ($mountOptions -cnotcontains 'nobrl') {
        throw "$($App.name) のAzure Filesに単独のnobrlオプションがありません。"
    }
    if ($options.ContainsKey('nolock') -or $options['local_lock'] -in @('all', 'posix', 'flock')) {
        throw "$($App.name) のSQLiteのロックが無効化されています。"
    }
    if ($App.properties.configuration.activeRevisionsMode -cne 'Single' -or $template.scale.maxReplicas -ne 1) {
        throw "$($App.name) の単一リビジョンまたは最大レプリカ数1が設定されていません。"
    }
    $dockerfileText = Get-Content -LiteralPath (Join-Path $PSScriptRoot "../../$Dockerfile") -Raw
    # 既知の公式イメージのUIDと、Dockerfile最終ステージの実行ユーザーを対応させます。
    $stages = @([regex]::Split($dockerfileText, '(?im)^\s*FROM\s+'))
    $lastStage = $stages[-1]
    $base = ($lastStage -split '\r?\n', 2)[0].Trim()
    $users = @([regex]::Matches($lastStage, '(?im)^\s*USER\s+([^\s#]+)\s*(?:#.*)?$'))
    if ($users.Count -eq 0 -or $users[-1].Groups[1].Value -cne $ExpectedUser) {
        throw "$($App.name) のDockerfile最終ステージの実行ユーザーが想定と異なります。"
    }
    if ($ExpectedUser -ceq '$APP_UID') {
        if ($base -cne 'mcr.microsoft.com/dotnet/aspnet:11.0' -or
            $lastStage -match '(?im)^\s*(?:ARG|ENV)\s+[^\r\n]*\bAPP_UID\b') {
            throw "$($App.name) の公式イメージまたはAPP_UIDの設定が想定と異なります。"
        }
    } else {
        $baseStages = @($stages | Select-Object -Skip 1 -SkipLast 1 | ForEach-Object {
            ($_ -split '\r?\n', 2)[0].Trim()
        } | Where-Object { $_ -match '\s+AS\s+base$' })
        if ($base -cne 'base' -or $baseStages.Count -ne 1 -or
            $baseStages[0] -notmatch '^node:24\.18\.0-bookworm-slim\s+AS\s+base$') {
            throw "$($App.name) の公式イメージが想定と異なります。"
        }
    }
    if ($options['uid'] -cne "$Uid" -or $options['file_mode'] -cnotmatch '^0?[0-7]{3}$' -or $options['dir_mode'] -cnotmatch '^0?[0-7]{3}$') {
        throw "$($App.name) のマウント所有者またはモードが設定されていません。"
    }
    $fileMode = [Convert]::ToInt32($options['file_mode'], 8)
    $directoryMode = [Convert]::ToInt32($options['dir_mode'], 8)
    if (($fileMode -band 384) -ne 384 -or ($directoryMode -band 448) -ne 448) {
        throw "$($App.name) の非rootユーザーにファイルの読み書きまたはディレクトリの操作権限がありません。"
    }

    $storageId = "$($App.properties.environmentId)/storages/$($volume.storageName)"
    $binding = @($Foundation | Where-Object { $_.type -eq 'Microsoft.App/managedEnvironments/storages' -and $_.id -eq $storageId })
    if ($binding.Count -ne 1 -or $binding[0].properties.azureFile.accessMode -cne 'ReadWrite') {
        throw "$($App.name) に同じ環境の読み書き可能なAzure Files構成が割り当てられていません。"
    }
    $file = $binding[0].properties.azureFile
    $account = @($Foundation | Where-Object { $_.type -eq 'Microsoft.Storage/storageAccounts' -and $_.name -eq $file.accountName })
    if ($account.Count -ne 1) {
        throw "$($App.name) のAzure Files接続先ストレージアカウントがありません。"
    }
    if ($account[0].properties.allowSharedKeyAccess -eq $false) {
        throw "$($App.name) のAzure Files接続先ストレージアカウントで共有キー認証が無効化されています。"
    }
    if ($file.accountKey -notmatch '\blistKeys\s*\(' -or $file.accountKey -notlike "*$($account[0].id)*") {
        throw "$($App.name) のAzure Files接続先ストレージアカウントまたは認証設定がありません。"
    }
    $shareId = "$($account[0].id)/fileServices/default/shares/$($file.shareName)"
    $share = @($Foundation | Where-Object { $_.type -eq 'Microsoft.Storage/storageAccounts/fileServices/shares' -and $_.id -eq $shareId })
    if ($share.Count -ne 1 -or $share[0].properties.enabledProtocols -cne 'SMB') {
        throw "$($App.name) にclassic SMBファイル共有が用意されていません。"
    }
    [pscustomobject]@{
        ShareId = $shareId
        DatabaseFileName = ($databasePath -split '/')[-1]
    }
}

<#
.SYNOPSIS
APIごとの永続化と4フロントエンドからのデータベース共有の隔離を一つの配備構成として検証します。
.PARAMETER Fixture
公開デモ構成と両方のテンプレートのsnapshot。
.NOTES
異なるクラウドリソースとしてDB用共有を保持し、配備名とイメージを変更した場合の共有IDとその中のSQLiteファイル名を比較します。
#>
function Test-AzurePersistence([hashtable]$Fixture) {
    $config = $Fixture.Config
    $foundation = $Fixture.Foundation.predictedResources
    $apps = @($Fixture.Apps.predictedResources | Where-Object { $_.type -eq 'Microsoft.App/containerApps' })
    if ($apps.Count -ne 6) { throw '公開デモのAPI 2件とフロントエンド4件が配備されません。' }

    $aspnet = $apps | Where-Object { $_.name -ceq $config.apps.aspnetApi.name }
    $node = $apps | Where-Object { $_.name -ceq $config.apps.nodeApi.name }
    $aspnetStorage = Assert-ApiPersistence $aspnet $foundation 'fixture.example.invalid/aspnet:latest' 'ConnectionStrings__Kizamu' 1654 'src/backends/aspnetcore/Dockerfile' '$APP_UID'
    $nodeStorage = Assert-ApiPersistence $node $foundation 'fixture.example.invalid/node:latest' 'KIZAMU_DATABASE_PATH' 1000 'src/backends/node/Dockerfile' 'node'
    if ($aspnetStorage.ShareId -eq $nodeStorage.ShareId) { throw '2つのAPIが同じファイル共有を使用しています。' }

    $databaseBindings = @($foundation | Where-Object {
        $_.type -eq 'Microsoft.App/managedEnvironments/storages' -and
        $_.properties.azureFile -and
        @($aspnetStorage.ShareId, $nodeStorage.ShareId) -like "*/storageAccounts/$($_.properties.azureFile.accountName)/fileServices/default/shares/$($_.properties.azureFile.shareName)"
    })
    foreach ($key in 'blazorAspnet', 'blazorNode', 'reactAspnet', 'reactNode') {
        $frontend = @($apps | Where-Object { $_.name -ceq $config.apps.$key.name })
        if ($frontend.Count -ne 1) { throw "$key のフロントエンドが配備されません。" }
        foreach ($volume in $frontend[0].properties.template.volumes) {
            $storageId = "$($frontend[0].properties.environmentId)/storages/$($volume.storageName)"
            if ($storageId -in $databaseBindings.id) { throw "$key にAPI専用のDBボリュームが割り当てられています。" }
        }
    }

    $redeployedApps = @($Fixture.RedeployedApps.predictedResources | Where-Object { $_.type -eq 'Microsoft.App/containerApps' })
    $redeployedFoundation = $Fixture.RedeployedFoundation.predictedResources
    $redeployedAspnet = $redeployedApps | Where-Object { $_.name -ceq $config.apps.aspnetApi.name }
    $redeployedNode = $redeployedApps | Where-Object { $_.name -ceq $config.apps.nodeApi.name }
    $nextAspnetStorage = Assert-ApiPersistence $redeployedAspnet $redeployedFoundation 'fixture.example.invalid/aspnet:second' 'ConnectionStrings__Kizamu' 1654 'src/backends/aspnetcore/Dockerfile' '$APP_UID'
    $nextNodeStorage = Assert-ApiPersistence $redeployedNode $redeployedFoundation 'fixture.example.invalid/node:second' 'KIZAMU_DATABASE_PATH' 1000 'src/backends/node/Dockerfile' 'node'
    if ($aspnetStorage.ShareId -cne $nextAspnetStorage.ShareId -or $nodeStorage.ShareId -cne $nextNodeStorage.ShareId) {
        throw '再配備時にAPIのファイル共有IDが変わります。'
    }
    if ($aspnetStorage.DatabaseFileName -cne $nextAspnetStorage.DatabaseFileName -or $nodeStorage.DatabaseFileName -cne $nextNodeStorage.DatabaseFileName) {
        throw '再配備時にAPIの共有内のSQLiteファイル名が変わります。'
    }
}

Test-AzurePersistence (Arrange-AzurePersistence)
Write-Output 'Azure共有デモの両APIが別々の永続ファイル共有にSQLiteを保存し、4フロントエンドから隔離されています。'
