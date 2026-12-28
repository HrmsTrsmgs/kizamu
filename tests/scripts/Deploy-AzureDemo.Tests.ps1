#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

# 実CLI/HTTPを使わずに配備の順序とイメージ参照を照合する。
. (Join-Path $PSScriptRoot 'test/ExpectedCalls.ps1')
$temporaryFiles = [Collections.Generic.List[string]]::new()
$authDirectories = [Collections.Generic.List[string]]::new()
$anonymousWslPath = '/fixture/anonymous'
$publishWslPath = '/fixture/auth'
$wslConfigDirectories = @{}
# ビルドで受け取った引数の境界を、コマンド文字列の照合とは別に確認します。
$imageBuildArguments = [Collections.Generic.List[object]]::new()
$deployScript = Join-Path $PSScriptRoot '../../scripts/Deploy-AzureDemo.ps1'
$publishScript = Join-Path $PSScriptRoot '../../scripts/Publish-AzureImages.ps1'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$registry = 'registry.example.invalid'
$tag = 'test-image'
$clientId = 'fixture.apps.googleusercontent.com'
$distribution = 'FixtureLinux'
$dockerRoot = if ($IsWindows) { '/fixture/root' } else { $root }
$rows = @(
    @{ Key = 'aspnetApi'; Repository = 'kizamu-api'; Dockerfile = 'src/backends/aspnetcore/Dockerfile'; PreviewName = 'aspnet-app'; Google = $false },
    @{ Key = 'nodeApi'; Repository = 'kizamu-node-api'; Dockerfile = 'src/backends/node/Dockerfile'; PreviewName = 'node-app'; Google = $false },
    @{ Key = 'blazor'; Repository = 'kizamu-web'; Dockerfile = 'src/frontends/dotnet/blazor/Dockerfile'; PreviewName = 'blazor-aspnet-app'; Google = $true },
    @{ Key = 'react'; Repository = 'kizamu-react'; Dockerfile = 'src/frontends/typescript/react/Dockerfile'; PreviewName = 'react-aspnet-app'; Google = $true }
)
$publicApps = @('blazor-aspnet-app', 'blazor-node-app', 'react-aspnet-app', 'react-node-app')
$taggedImages = @{}
$existingImages = @{
    aspnetApi = "ghcr.io/fixtureowner/kizamu-api:$tag"
    nodeApi = "ghcr.io/fixtureowner/kizamu-node-api:$tag"
    blazor = "ghcr.io/fixtureowner/kizamu-web:$tag"
    react = "ghcr.io/fixtureowner/kizamu-react:$tag"
}
$currentImages = @{}
foreach ($row in $rows) {
    $taggedImages[$row.Key] = "$registry/$($row.Repository):$tag"
    $currentImages[$row.Key] = "existing.example.invalid/$($row.Repository):current"
}

<#
.SYNOPSIS
Azure CLIの代役として配備テンプレートとパラメーターの内容を照合します。
.OUTPUTS
System.Object
期待値として登録したCLIの応答。
.NOTES
パラメーターの一時ファイルが片付けられたか後で確認できます。実際のAzure操作は行いません。
#>
function Invoke-FakeAz {
    $parts = @($args)
    $templateIndex = [Array]::IndexOf($parts, '--template-file')
    if ($templateIndex -ge 0) {
        $template = Split-Path $parts[$templateIndex + 1] -Leaf
        if ([IO.Path]::GetFullPath($parts[$templateIndex + 1]) -ne [IO.Path]::GetFullPath((Join-Path $root "infra/azure/$template"))) {
            throw 'Bicepの参照先が異なります。'
        }
        $parts[$templateIndex + 1] = $template
        $parametersIndex = [Array]::IndexOf($parts, '--parameters')
        $file = ([string]$parts[$parametersIndex + 1]).TrimStart('@')
        $temporaryFiles.Add($file)
        $parameters = (Get-Content -LiteralPath $file -Raw | ConvertFrom-Json).parameters
        if (($parameters.config.value | ConvertTo-Json -Depth 20 -Compress) -cne (Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json | ConvertTo-Json -Depth 20 -Compress)) {
            throw 'Bicepに渡す構成が異なります。'
        }
        if ($template -eq 'apps.bicep') {
            $images = $parameters.images.value
            if ($images.PSObject.Properties.Name.Count -ne 4 -or $parameters.googleClientId.value -cne $clientId) { throw '配備に渡すイメージ数またはクライアントIDが異なります。' }
            foreach ($key in $expectedImages.Keys) {
                if ($images.$key -cne $expectedImages[$key]) { throw "配備するイメージの対応が異なります: $key" }
            }
        }
        $parts[$parametersIndex + 1] = '<json>'
    }
    Complete-Call "az $($parts -join ' ')"
}

<#
.SYNOPSIS
発行または匿名照合で実際に作成された認証ディレクトリかを確認し、片付けの検証対象へ記録します。
.PARAMETER Path
Dockerの認証ディレクトリとして渡されたパス。
.NOTES
テスト専用の一時領域の直下に存在するディレクトリを記録します。同じ場所は重複して記録しません。
#>
function Register-AuthDirectory([string]$Path) {
    $fullPath = [IO.Path]::GetFullPath($Path)
    if ([IO.Path]::GetDirectoryName($fullPath) -ne $temporaryRoot -or
        -not (Test-Path -LiteralPath $fullPath -PathType Container)) {
        throw 'テストで作成した認証用一時領域ではありません。'
    }
    if (-not $authDirectories.Contains($fullPath)) { $authDirectories.Add($fullPath) }
}

<#
.SYNOPSIS
発行と匿名照合のDocker CLI引数とログイン入力を照合し、実行結果を再現します。
.PARAMETER Arguments
検証対象から受け取ったDocker引数の配列。
.PARAMETER LoginInput
ログイン時に標準入力へ渡されたテスト用の入力値。
.OUTPUTS
System.Object
照合した呼び出しに設定した標準出力。
.NOTES
専用の認証領域と引数を確認し、ビルドで受け取った引数の配列も記録します。実際のDocker操作は行いません。
#>
function Invoke-FakeDocker([object[]]$Arguments, [object[]]$LoginInput) {
    $parts = @($Arguments)
    if ($parts[0] -ne '--config') { throw 'Dockerに隔離した認証領域が指定されていません。' }
    $configDirectory = $parts[1]
    if ($IsWindows) {
        $expectedWslPath = if ($parts[2] -ceq 'manifest') { $anonymousWslPath } else { $publishWslPath }
        if ($configDirectory -cne $expectedWslPath -or -not $wslConfigDirectories.ContainsKey($configDirectory)) {
            throw 'WSLの認証パスが異なります。'
        }
        $configDirectory = $wslConfigDirectories[$configDirectory]
    }
    if ($parts[2] -ceq 'manifest') {
        Assert-AnonymousDockerConfig $configDirectory
        Complete-Call "docker --config <anonymous> $($parts[2..($parts.Count - 1)] -join ' ')"
        return
    }
    Register-AuthDirectory $configDirectory
    $parts[1] = '<auth>'
    if ($parts[2] -eq 'login') {
        if ($LoginInput.Count -ne 1 -or $LoginInput[0] -cne 'fixture-login-input') { throw 'ログイン入力が異なります。' }
    }
    if ($parts[2] -eq 'build') { $imageBuildArguments.Add($parts.Clone()) }
    $parts = @($parts | ForEach-Object { ([string]$_).Replace($dockerRoot, '<root>') })
    Complete-Call "docker $($parts -join ' ')"
}

<#
.SYNOPSIS
WSLの代役として対象ディストリビューションと呼び出し形式を照合し、パス変換・Docker操作を再現します。
.OUTPUTS
System.Object
該当するパス変換またはDocker CLIに設定した応答。
.NOTES
引数と標準入力が期待と異なる場合は例外とします。
#>
function Invoke-FakeWsl {
    if (($args[0..1] -join ' ') -cne "-d $distribution") { throw 'WSLディストリビューションの指定が異なります。' }
    # 直書きの -- はPowerShell関数の呼び出しでは消費されるが、配列から渡す場合は残る。
    $commandIndex = if ($args[2] -ceq '--') { 3 } else { 2 }
    $command = @($args[$commandIndex..($args.Count-1)])
    if ($command[0] -eq 'wslpath') {
        if ($command[1] -ne '-a') { throw 'WSLへのパス変換引数が異なります。' }
        if ($command[2] -ceq $root.Replace('\', '/')) {
            Complete-Call 'wslpath <root>'
        } else {
            Register-AuthDirectory $command[2]
            if ($expectedCalls.Count -gt 0 -and $expectedCalls.Peek().Command -ceq 'wslpath <anonymous>') {
                $wslConfigDirectories[$anonymousWslPath] = $command[2]
                Complete-Call 'wslpath <anonymous>'
            } else {
                $wslConfigDirectories[$publishWslPath] = $command[2]
                Complete-Call 'wslpath <auth>'
            }
        }
    } elseif ($command[0] -eq 'docker') {
        Invoke-FakeDocker -Arguments @($command[1..($command.Count-1)]) -LoginInput @($input)
    } else {
        throw '予期しないWSLの呼び出しです。'
    }
}

<#
.SYNOPSIS
Dockerのマニフェスト照合で専用の一時設定に認証情報が含まれていないことを確認します。
.PARAMETER Path
Dockerのグローバルオプションで指定された構成ディレクトリ。
.NOTES
GHCRの空の認証エントリを確認し、既定の認証先や資格情報ヘルパーを使う構成は例外とします。
#>
function Assert-AnonymousDockerConfig([string]$Path) {
    $configDirectory = [IO.Path]::GetFullPath($Path)
    if ($env:DOCKER_CONFIG -and $configDirectory -eq [IO.Path]::GetFullPath($env:DOCKER_CONFIG)) {
        throw 'Dockerに専用の一時設定が指定されていません。'
    }
    Register-AuthDirectory $configDirectory

    try {
        $config = Get-Content -LiteralPath (Join-Path $configDirectory 'config.json') -Raw | ConvertFrom-Json -AsHashtable
    } catch {
        throw '匿名照合用のDocker設定を読み取れません。'
    }
    $auths = $config['auths']
    $helpers = $config['credHelpers']
    if ($config['credsStore'] -or ($helpers -and $helpers.Count -gt 0) -or
        $auths -isnot [Collections.IDictionary] -or -not $auths.Contains('ghcr.io')) {
        throw 'Dockerの匿名照合にはGHCRの空の認証エントリが必要です。'
    }
    foreach ($auth in $auths.Values) {
        if ($auth -isnot [Collections.IDictionary] -or $auth.Count -ne 0) { throw 'Dockerの匿名照合用設定に認証情報があります。' }
    }
}

<#
.SYNOPSIS
ネイティブDockerの代役として匿名照合または発行処理の入力を確認し、設定済みの応答を返します。
.OUTPUTS
System.Object
該当するDocker CLIに設定した標準出力。
#>
function Invoke-FakeNativeDocker {
    if ($IsWindows) { throw 'Windows上のDocker呼び出しには指定したWSLが必要です。' }
    Invoke-FakeDocker -Arguments $args -LoginInput @($input)
}

<#
.SYNOPSIS
公開画面のHTTP要求先とタイムアウトを照合し、設定済みの応答を返します。
.PARAMETER Uri
取得を要求した公開画面のURL。
.PARAMETER TimeoutSec
HTTP要求へ指定したタイムアウト秒数。
.OUTPUTS
System.Object
期待値として登録したHTTP画面の応答。
#>
function Invoke-FakeWebRequest([string]$Uri, [int]$TimeoutSec) {
    Complete-Call "web $Uri $TimeoutSec"
}

<#
.SYNOPSIS
APIのヘルス確認要求先とタイムアウトを照合し、設定済みの応答を返します。
.PARAMETER Uri
確認対象のAPI URL。
.PARAMETER TimeoutSec
HTTP要求へ指定したタイムアウト秒数。
.OUTPUTS
System.Object
期待値として登録したAPI応答。
#>
function Invoke-FakeRestMethod([string]$Uri, [int]$TimeoutSec) {
    Complete-Call "rest $Uri $TimeoutSec"
}

<#
.SYNOPSIS
実時間を待機せず再試行間隔を期待値と照合します。
.PARAMETER Seconds
要求された待機時間（秒）。
#>
function Invoke-FakeSleep([int]$Seconds) {
    Complete-Call "sleep $Seconds"
}

# エイリアスが環境に存在する場合も、実CLI・通信コマンドへは到達させない。
Set-Alias -Name az -Value Invoke-FakeAz -Scope Local -Force
Set-Alias -Name wsl.exe -Value Invoke-FakeWsl -Scope Local -Force
Set-Alias -Name docker -Value Invoke-FakeNativeDocker -Scope Local -Force
Set-Alias -Name Invoke-WebRequest -Value Invoke-FakeWebRequest -Scope Local -Force
Set-Alias -Name Invoke-RestMethod -Value Invoke-FakeRestMethod -Scope Local -Force
Set-Alias -Name Start-Sleep -Value Invoke-FakeSleep -Scope Local -Force

<#
.SYNOPSIS
指定したBicepテンプレートのプレビューまたは実配備のCLI呼び出しを期待値として登録します。
.PARAMETER Name
基盤・アプリいずれかのBicepテンプレートのベース名。
.PARAMETER Preview
プレビューのwhat-if操作を期待する場合はtrue。
.PARAMETER ExitCode
CLIの終了コード。省略時は0で、非0で失敗を再現します。
#>
function Expect-Template([string]$Name, [bool]$Preview, [int]$ExitCode = 0) {
    if ($Preview) {
        Expect-Call "az deployment group what-if --resource-group test-group --template-file $Name.bicep --parameters <json> --no-pretty-print --query changes[?changeType!='Ignore'].{resource:resourceId,change:changeType,properties:delta[].path} -o json" "plan-$Name" -ExitCode $ExitCode
    } else {
        Expect-Call "az deployment group create --resource-group test-group --name kizamu-$Name --template-file $Name.bicep --parameters <json> --mode Incremental --output none" -ExitCode $ExitCode
    }
}

<#
.SYNOPSIS
既存のGHCRイメージを使う配備で四種類のイメージを匿名で照合する期待値を登録します。
.PARAMETER MissingImage
最初のマニフェスト照合でCLIが失敗する場合に指定します。
#>
function Expect-ExistingImages([switch]$MissingImage) {
    if ($IsWindows) { Expect-Call 'wslpath <anonymous>' $anonymousWslPath }
    foreach ($row in $rows) {
        $command = "docker --config <anonymous> manifest inspect $($existingImages[$row.Key])"
        if ($MissingImage) {
            Expect-Call $command -ExitCode 1
            return
        }
        Expect-Call $command '{"schemaVersion":2}'
    }
}

<#
.SYNOPSIS
配布先レジストリの接続先を取得する期待値を登録します。
#>
function Expect-Registry {
    Expect-Call 'az acr show --name test-registry --query loginServer -o tsv' $registry
}

<#
.SYNOPSIS
イメージ発行に必要なホスト・認証・ビルド・発行の順序を期待値として登録します。
.PARAMETER BuildFailure
最初のイメージのビルドで異常終了するケースを指定します。
.PARAMETER PushFailure
最初のイメージの発行で異常終了するケースを指定します。
.PARAMETER LoginFailure
レジストリへのログインが失敗するケースを指定します。
.PARAMETER RootPathFailure
Windowsでビルド元のパス変換が失敗するケースを指定します。
.PARAMETER AuthPathFailure
Windowsで認証領域のパス変換が失敗するケースを指定します。
.PARAMETER NoticeBuildArguments
注記を渡すイメージのキーと、そのイメージに期待する注記のビルド引数の対応。
.NOTES
失敗を指定した地点までだけ期待呼び出しに登録します。
#>
function Expect-Publish([switch]$BuildFailure, [switch]$PushFailure, [switch]$LoginFailure, [switch]$RootPathFailure, [switch]$AuthPathFailure, [hashtable]$NoticeBuildArguments = @{}) {
    Expect-Registry
    if ($IsWindows) {
        if ($RootPathFailure) { Expect-Call 'wslpath <root>' -ExitCode 7; return }
        Expect-Call 'wslpath <root>' '/fixture/root'
        if ($AuthPathFailure) { Expect-Call 'wslpath <auth>' -ExitCode 7; return }
        Expect-Call 'wslpath <auth>' $publishWslPath
    }
    Expect-Call 'az acr login --name test-registry --expose-token --query accessToken -o tsv' 'fixture-login-input'
    $loginCommand = "docker --config <auth> login $registry --username 00000000-0000-0000-0000-000000000000 --password-stdin"
    if ($LoginFailure) { Expect-Call $loginCommand -ExitCode 7; return }
    Expect-Call $loginCommand 'mock-login-output'
    foreach ($row in $rows) {
        $target = "$registry/$($row.Repository):$tag"
        $build = "docker --config <auth> build --file <root>/$($row.Dockerfile) --tag $target"
        if ($row.Google) { $build += " --build-arg GOOGLE_CLIENT_ID=$clientId" }
        if ($NoticeBuildArguments.ContainsKey($row.Key)) { $build += " --build-arg $($NoticeBuildArguments[$row.Key])" }
        if ($BuildFailure) {
            Expect-Call "$build <root>" -ExitCode 7
            return
        }
        Expect-Call "$build <root>" "mock-build-$($row.Key)"
        if ($PushFailure) {
            Expect-Call "docker --config <auth> push $target" -ExitCode 7
            return
        }
        Expect-Call "docker --config <auth> push $target" "mock-push-$($row.Key)"
    }
}

<#
.SYNOPSIS
既存イメージの照合から基盤・アプリの配備までの共通手順を期待値として登録します。
.PARAMETER AppExitCode
アプリ配備のCLI終了コード。省略時は0。
#>
function Expect-ExistingImageDeployment([int]$AppExitCode = 0) {
    Expect-ExistingImages
    Expect-Template 'foundation' $false
    Expect-Template 'apps' $false -ExitCode $AppExitCode
}

<#
.SYNOPSIS
公開画面が指定のHTTP状態を返し続け、ヘルス確認を再試行する期待値を登録します。
.PARAMETER App
失敗を再現する公開アプリのテスト用の名前。
.PARAMETER StatusCode
再試行の起因となるHTTP状態コード。
.PARAMETER Attempts
確認先への要求回数。
.NOTES
要求と要求の間には既定の待機を登録し、最後の要求後の待機は登録しません。
#>
function Expect-PublicHealthFailure([string]$App, [int]$StatusCode, [int]$Attempts) {
    Expect-Call "az containerapp show --resource-group test-group --name $App --query properties.configuration.ingress.fqdn -o tsv" "$App.example.invalid"
    for ($attempt = 0; $attempt -lt $Attempts; $attempt++) {
        Expect-Call "web https://$App.example.invalid/ 60" @{ StatusCode = $StatusCode; Content = 'Kizamu' }
        if ($attempt -lt ($Attempts - 1)) { Expect-Call 'sleep 5' }
    }
}

<#
.SYNOPSIS
四つの公開アプリについて、画面とAPI中継から正常応答が返る期待値を順に登録します。
#>
function Expect-PublicHealthChecks {
    foreach ($app in $publicApps) {
        Expect-Call "az containerapp show --resource-group test-group --name $app --query properties.configuration.ingress.fqdn -o tsv" "$app.example.invalid"
        Expect-Call "web https://$app.example.invalid/ 60" @{ StatusCode = [int][System.Net.HttpStatusCode]::OK; Content = 'Kizamu' }
        Expect-Call "rest https://$app.example.invalid/api/health 60" @{ status = 'ok' }
    }
}

<#
.SYNOPSIS
イメージを新規発行して配備し、四つの公開画面を確認する一連のCLIとHTTP呼び出しを期待値として登録します。
.PARAMETER NoticeBuildArguments
注記を渡すイメージのキーと、そのイメージに期待する注記のビルド引数の対応。
#>
function Expect-NewImageDeployment([hashtable]$NoticeBuildArguments = @{}) {
    Expect-Template 'foundation' $false
    Expect-Registry
    Expect-Publish -NoticeBuildArguments $NoticeBuildArguments
    Expect-Template 'apps' $false
    Expect-PublicHealthChecks
}

<#
.SYNOPSIS
配備またはイメージ発行のケースを実行し、終了理由・呼び出し履歴・一時領域の片付けを確認します。
.PARAMETER Options
配備またはイメージ発行スクリプトへ追加で渡すケースの設定。
.PARAMETER ExpectedError
期待する例外メッセージ。成功を期待する場合は空にします。
.PARAMETER Publish
指定時は配備全体ではなくイメージ発行だけを実行します。
.OUTPUTS
System.Object
検証対象から受け取った通常出力と情報メッセージ。
.NOTES
期待値との不一致や一時領域の残存を例外として報告します。
#>
function Invoke-DeploymentCase([hashtable]$Options, [string]$ExpectedError, [switch]$Publish) {
    $failure = $null
    $output = @()
    try {
        if ($Publish) {
            $output = & $publishScript -ConfigPath $configPath -GoogleClientId $clientId -Distribution $distribution @Options 6>&1
        } else {
            $output = & $deployScript -ConfigPath $configPath -GoogleClientId $clientId -Distribution $distribution @Options 6>&1
        }
    } catch {
        $failure = $_.Exception.Message
    }
    if ($failure -cne $ExpectedError -and ($failure -or $ExpectedError)) { throw "終了理由が異なります。期待: $ExpectedError / 実際: $failure" }
    Assert-ExpectedCallsCompleted
    foreach ($file in $temporaryFiles) {
        if (Test-Path -LiteralPath $file) { throw 'Bicepへ渡した一時JSONが残っています。' }
    }
    foreach ($directory in $authDirectories) {
        if (Test-Path -LiteralPath $directory) { throw 'Docker用認証領域が残っています。' }
    }
    $temporaryFiles.Clear()
    $authDirectories.Clear()
    $wslConfigDirectories.Clear()
    $output
}

$temporaryRoot = [IO.Directory]::CreateTempSubdirectory('kizamu-deploy-tests-').FullName
$configPath = Join-Path $temporaryRoot 'demo.json'
$tempVariables = if ($IsWindows) { @('TMP', 'TEMP') } else { @('TMPDIR') }
$originalTempValues = @{}
$originalNotice = $env:KIZAMU_ENVIRONMENT_NOTICE
try {
    foreach ($name in $tempVariables) { $originalTempValues[$name] = [Environment]::GetEnvironmentVariable($name) }
    foreach ($name in $tempVariables) { [Environment]::SetEnvironmentVariable($name, $temporaryRoot) }
    $env:KIZAMU_ENVIRONMENT_NOTICE = $null
    @{
        resourceGroup = 'test-group'; location = 'test-location'; registryName = 'test-registry'
        registrySku = 'test-sku'; environmentName = 'test-env'; logsName = 'test-logs'
        pullIdentityName = 'test-pull'; deploymentIdentityName = 'test-deploy'
        githubRepository = 'FixtureOwner/test'; githubEnvironment = 'preview'
        apps = @{
            aspnetApi = @{ name = 'aspnet-app' }; nodeApi = @{ name = 'node-app' }
            blazorAspnet = @{ name = 'blazor-aspnet-app' }; blazorNode = @{ name = 'blazor-node-app' }
            reactAspnet = @{ name = 'react-aspnet-app' }; reactNode = @{ name = 'react-node-app' }
        }
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $configPath -Encoding utf8

    $expectedImages = $existingImages
    Expect-ExistingImageDeployment
    Expect-PublicHealthChecks
    $output = @(Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true })
    if (($output -join ' ') -notlike '*react-node-app OK https://react-node-app.example.invalid*') { throw '公開経路の確認結果がありません。' }
    Write-Output '指定タグのGHCRイメージ4件を匿名で照合し、同じ参照で配備して4公開画面を順に確認します。'

    foreach ($useExisting in @($false, $true)) {
        if ($useExisting) { Expect-ExistingImages }
        Expect-Template 'foundation' $true
        Expect-Template 'apps' $true
        $output = @(Invoke-DeploymentCase @{ ImageTag = $tag; Preview = $true; UseExistingImages = $useExisting })
        if (($output -join ',') -cne 'plan-foundation,plan-apps') { throw 'タグ指定時のプレビュー出力が異なります。' }
    }
    Write-Output 'タグ指定のプレビューはGHCRの4イメージを参照し、既存イメージ指定時だけ匿名で事前照合します。'

    $expectedImages = $currentImages
    Expect-Template 'foundation' $true
    foreach ($row in $rows) {
        Expect-Call "az containerapp show --resource-group test-group --name $($row.PreviewName) --query properties.template.containers[0].image -o tsv" $currentImages[$row.Key]
    }
    Expect-Template 'apps' $true
    $output = @(Invoke-DeploymentCase @{ Preview = $true })
    if (($output -join ',') -cne 'plan-foundation,plan-apps') { throw 'タグなしのプレビュー出力が異なります。' }
    Write-Output 'タグなしのプレビューは各種別の既存の4イメージをそのまま参照します。'

    $expectedImages = $existingImages
    Expect-ExistingImageDeployment
    Expect-PublicHealthFailure 'blazor-aspnet-app' ([int][System.Net.HttpStatusCode]::NoContent) 6
    Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true } -ExpectedError 'blazor-aspnet-app の公開経路を確認できませんでした: 画面の応答が不正です。'
    Write-Output 'HTTP OK以外の画面応答では従来どおり再試行し、失敗を報告します。'

    $expectedImages = $taggedImages
    Expect-NewImageDeployment
    $output = @(Invoke-DeploymentCase @{ ImageTag = $tag })
    if ($output -notcontains 'mock-login-output') { throw 'Dockerログインの出力が転送されていません。' }
    foreach ($row in $rows) {
        if ($output -notcontains "mock-build-$($row.Key)" -or $output -notcontains "mock-push-$($row.Key)") { throw 'ビルドまたはpushの出力が転送されていません。' }
    }
    Write-Output '通常配備では4イメージを順にビルド・pushし、画面用2件だけにGoogle設定を渡します。'

    $noticeBuildArguments = @{
        blazor = 'ENVIRONMENT_NOTICE_JSON="テスト用の注記 \"確認\""'
        react = 'VITE_ENVIRONMENT_NOTICE=テスト用の注記 "確認"'
    }
    $imageBuildArguments.Clear()
    try {
        $env:KIZAMU_ENVIRONMENT_NOTICE = 'テスト用の注記 "確認"'
        Expect-NewImageDeployment -NoticeBuildArguments $noticeBuildArguments

        [void](Invoke-DeploymentCase @{ ImageTag = $tag })

        foreach ($key in $noticeBuildArguments.Keys) {
            $builds = @($imageBuildArguments.Where({ $_ -ccontains $taggedImages[$key] }))
            if ($builds.Count -ne 1) { throw "$key のビルドを1回期待しました。" }
            $noticeIndex = [Array]::IndexOf($builds[0], $noticeBuildArguments[$key])
            if ($noticeIndex -lt 1 -or $builds[0][$noticeIndex - 1] -cne '--build-arg') {
                throw "$key で注記の値が一つのビルド引数として渡されていません。"
            }
        }
    } finally {
        $env:KIZAMU_ENVIRONMENT_NOTICE = $null
    }
    Write-Output '環境注記を通常配備で画面用2件だけにビルド引数として渡します。'

    Expect-Template 'foundation' $true -ExitCode 7
    Invoke-DeploymentCase @{ Preview = $true } -ExpectedError 'Azure CLIが失敗しました: az deployment group'
    $expectedImages = $existingImages
    Expect-ExistingImageDeployment -AppExitCode 7
    Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true } -ExpectedError 'Azure CLIが失敗しました: az deployment group'
    Write-Output 'プレビュー・配備のBicep操作で失敗した場合も、一時JSONを削除してCLIの例外を返します。'

    Expect-Publish -BuildFailure
    Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'Dockerが失敗しました: build'
    Expect-Publish -PushFailure
    Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'Dockerが失敗しました: push'
    Expect-Publish -LoginFailure
    Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'レジストリへのサインインに失敗しました。'
    if ($IsWindows) {
        # ルートの変換失敗は認証パスをCLIへ渡す前なので、一時領域を直接確認する。
        Expect-Publish -RootPathFailure
        Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'WSLのビルドパスを取得できませんでした。'
        $remaining = @(Get-ChildItem -LiteralPath $temporaryRoot -Directory -Force)
        if ($remaining.Count -ne 0) { throw 'ルートの変換失敗後に認証領域が残っています。' }
        Expect-Publish -AuthPathFailure
        Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'WSLの認証パスを取得できませんでした。'
    }
    Expect-ExistingImages -MissingImage
    Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true } -ExpectedError "Dockerが失敗しました: manifest inspect $($existingImages.aspnetApi)"
    Invoke-DeploymentCase @{ Preview = $true; UseExistingImages = $true } -ExpectedError '既存イメージの指定にはImageTagが必要です。'
    Invoke-DeploymentCase @{} -ExpectedError 'デプロイにはImageTagを指定してください。'
    Write-Output '照合・パス変換・ログイン・ビルド・pushの失敗時とタグ欠落時は後続処理を行わず、生成した一時領域を片付けます。'
} finally {
    $env:KIZAMU_ENVIRONMENT_NOTICE = $originalNotice
    foreach ($name in $originalTempValues.Keys) { [Environment]::SetEnvironmentVariable($name, $originalTempValues[$name]) }
    [IO.Directory]::Delete($temporaryRoot, $true)
}
