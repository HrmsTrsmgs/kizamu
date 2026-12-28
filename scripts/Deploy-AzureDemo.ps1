#Requires -Version 7.0

<#
.SYNOPSIS
Azureの配布基盤とアプリを指定された構成・イメージで配備します。
.PARAMETER ImageTag
配布するイメージのタグ。実配備と既存イメージ利用では必須です。
.PARAMETER ConfigPath
配布先リソースとアプリの定義を持つJSON構成ファイル。
.PARAMETER Distribution
イメージを発行する際にWindowsで利用するWSLディストリビューション名。
.PARAMETER GoogleClientId
公開画面のGoogleログイン設定に使用するOAuthクライアントID。省略時は環境変数GOOGLE_CLIENT_IDの値を使用し、プレビューや既存イメージ利用でも有効な値が必要です。
.PARAMETER UseExistingImages
指定時は既にレジストリにあるイメージを照合し、ビルド・発行を省略します。
.PARAMETER Preview
指定時は配備を変更せずwhat-if結果を確認します。タグ省略時は現在のイメージを使用します。
.OUTPUTS
System.Object
プレビュー結果、または配備・疎通確認の実行出力。
.NOTES
構成やCLI操作に問題がある場合は後続の工程へ進まず例外を通知します。
#>
param(
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')][string]$ImageTag,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../infra/azure/demo.json'),
    [string]$Distribution = 'Ubuntu',
    [string]$GoogleClientId = $env:GOOGLE_CLIENT_ID,
    [switch]$UseExistingImages,
    [switch]$Preview
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'azure/Common.ps1')
. (Join-Path $PSScriptRoot 'Docker.ps1')
$config = Read-AzureConfig $ConfigPath
$infra = Join-Path $PSScriptRoot '../infra/azure'
if (-not $Preview -and -not $ImageTag) { throw 'デプロイにはImageTagを指定してください。' }
if ($GoogleClientId -notmatch '^[A-Za-z0-9_.-]+\.apps\.googleusercontent\.com$') { throw '有効なGoogle OAuthクライアントIDを指定してください。' }

$imageDefinitions = Get-AzureImageDefinitions
$owner = $config.githubRepository.Split('/')[0].ToLowerInvariant()
if ($UseExistingImages) {
    if (-not $ImageTag) { throw '既存イメージの指定にはImageTagが必要です。' }
    $dockerHost = New-DockerHost -Distribution $Distribution
    $authDir = [IO.Directory]::CreateTempSubdirectory('kizamu-ghcr-').FullName
    try {
        @{ auths = @{ 'ghcr.io' = @{} } } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $authDir 'config.json')
        $dockerAuthDir = Resolve-DockerPath -DockerHost $dockerHost -Path $authDir -RequirePath
        foreach ($image in $imageDefinitions) {
            $reference = "ghcr.io/$owner/$($image.Repository):$ImageTag"
            Invoke-DockerCommand $dockerHost @('--config', $dockerAuthDir, 'manifest', 'inspect', $reference) | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Dockerが失敗しました: manifest inspect $reference" }
        }
    } finally {
        [IO.Directory]::Delete($authDir, $true)
    }
}

Invoke-AzureTemplate -Config $config -Template (Join-Path $infra 'foundation.bicep') -Name 'kizamu-foundation' -Preview:$Preview

$images = @{}
if ($ImageTag) {
    $registry = if ($UseExistingImages -or $Preview) { "ghcr.io/$owner" } else { Invoke-Az acr show --name $config.registryName --query loginServer -o tsv }
    foreach ($image in $imageDefinitions) {
        $images[$image.Key] = "$registry/$($image.Repository):$ImageTag"
    }
} else {
    # プレビューでは現在のイメージを使い、構成だけの差を確認する。
    foreach ($image in $imageDefinitions) {
        $images[$image.Key] = Invoke-Az containerapp show --resource-group $config.resourceGroup --name $config.apps.($image.PreviewAppKey).name --query 'properties.template.containers[0].image' -o tsv
    }
}
if (-not $Preview -and -not $UseExistingImages) {
    & (Join-Path $PSScriptRoot 'Publish-AzureImages.ps1') -ConfigPath $ConfigPath -ImageTag $ImageTag -Distribution $Distribution -GoogleClientId $GoogleClientId
}
Invoke-AzureTemplate -Config $config -Template (Join-Path $infra 'apps.bicep') -Name 'kizamu-apps' -AdditionalParameters @{ images = $images; googleClientId = $GoogleClientId } -Preview:$Preview
if (-not $Preview) { & (Join-Path $PSScriptRoot 'Test-AzureDemo.ps1') -ConfigPath $ConfigPath }
