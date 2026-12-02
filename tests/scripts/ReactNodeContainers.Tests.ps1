#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$dockerRoot = if ($IsWindows) { '/fixture/root with spaces' } else { $root }
$expected = [Collections.Generic.Queue[object]]::new()
$state = @{ Distribution = 'Ubuntu'; Id = $null }

function Expect-Call([string]$Command, $Result, [int]$ExitCode = 0) {
    $expected.Enqueue(@{ Command = $Command; Result = $Result; ExitCode = $ExitCode })
}

function Complete-Call([string]$Command) {
    if ($expected.Count -eq 0) { throw "予期しない呼び出しです: $Command" }
    $call = $expected.Dequeue()
    if ($call.Command -cne $Command) { throw "呼び出し順序または引数が異なります。期待: $($call.Command) / 実際: $Command" }
    $global:LASTEXITCODE = $call.ExitCode
    if ($null -ne $call.Result) { $call.Result }
}

function Invoke-FakeDocker {
    $normalized = foreach ($argument in $args) {
        $value = ([string]$argument).Replace($dockerRoot, '<root>')
        if ($value -match '^kizamu-test-(?:(?:backend|frontend)[:-])?([a-f0-9]{32})$') {
            if ($null -eq $state.Id) { $state.Id = $Matches[1] }
            if ($Matches[1] -cne $state.Id) { throw '検証用資源の識別子が一致しません。' }
            $value = $value.Replace($state.Id, '<id>')
        }
        $value
    }
    Complete-Call "docker $($normalized -join ' ')"
}

function Invoke-FakeWsl {
    if (($args[0..1] -join ' ') -cne "-d $($state.Distribution)") { throw 'WSLディストリビューションが異なります。' }
    # コンパイラの呼び出し形式による -- の有無だけを正規化して前後を比較する。
    $index = if ($args[2] -ceq '--') { 3 } else { 2 }
    $command = @($args[$index..($args.Count-1)])
    if ($command[0] -eq 'wslpath') {
        if ($command.Count -ne 3 -or $command[1] -ne '-a' -or $command[2] -cne $root.Replace('\', '/')) {
            throw 'ビルド元のパス変換引数が異なります。'
        }
        Complete-Call 'wslpath <root>'
    } elseif ($command[0] -eq 'docker') {
        $dockerArguments = @($command[1..($command.Count-1)])
        Invoke-FakeDocker @dockerArguments
    } else {
        throw '予期しないWSLの操作です。'
    }
}

function Invoke-FakeWebRequest([string]$Uri, [switch]$UseBasicParsing, [int]$TimeoutSec) {
    if (-not $UseBasicParsing) { throw 'HTTP確認でUseBasicParsingが指定されていません。' }
    Complete-Call "web $Uri $TimeoutSec"
}
function Invoke-FakeSleep([int]$Milliseconds) {
    Complete-Call "sleep $Milliseconds"
}

Set-Alias -Name wsl.exe -Value Invoke-FakeWsl -Scope Local -Force
Set-Alias -Name docker -Value Invoke-FakeDocker -Scope Local -Force
Set-Alias -Name Invoke-WebRequest -Value Invoke-FakeWebRequest -Scope Local -Force
Set-Alias -Name Start-Sleep -Value Invoke-FakeSleep -Scope Local -Force

function Expect-Path {
    if ($IsWindows) { Expect-Call 'wslpath <root>' $dockerRoot }
}

function Invoke-Case([string]$Script, [hashtable]$Options = @{}, [string]$ExpectedError) {
    $state.Id = $null
    $failure = $null
    $output = @()
    try {
        $output = & (Join-Path $root "scripts/$Script") @Options 6>&1
    } catch {
        $failure = $_.Exception.Message
    }
    if ($failure -cne $ExpectedError -and ($failure -or $ExpectedError)) { throw "終了理由が異なります。期待: $ExpectedError / 実際: $failure" }
    if ($expected.Count -ne 0) { throw "未実行の呼び出しがあります: $($expected.Peek().Command)" }
    $output
}

$localBuilds = @(
    'docker build -f <root>/src/backends/node/Dockerfile -t kizamu-node-api:local <root>',
    'docker build -f <root>/src/frontends/react/Dockerfile -t kizamu-react:local <root>'
)
foreach ($case in @(
    @{ Options = @{}; Distribution = 'Ubuntu' },
    @{ Options = @{ Distribution = 'FixtureLinux' }; Distribution = 'FixtureLinux' }
)) {
    $state.Distribution = $case.Distribution
    Expect-Path
    Expect-Call $localBuilds[0] 'node output'
    Expect-Call $localBuilds[1] 'react output'
    $output = @(Invoke-Case 'Build-ReactNodeImages.ps1' $case.Options)
    if ($output -notcontains 'node output' -or $output -notcontains 'react output' -or ($output -join ' ') -notlike '*kizamu-node-api:local と kizamu-react:local をビルドしました。*') {
        throw 'ローカルイメージ作成の出力が異なります。'
    }
}
$state.Distribution = 'Ubuntu'
Expect-Path
Expect-Call $localBuilds[0] 'node output'
Expect-Call $localBuilds[1] -ExitCode 1
Invoke-Case 'Build-ReactNodeImages.ps1' -ExpectedError 'Reactイメージのビルドに失敗しました。'
Write-Output 'ローカルイメージは指定のディストリビューションで順番にビルドし、後続の失敗で先に作成したイメージを削除しません。'

# 利用する資源名は一つの検証に固有で、その生成・破棄順を固定した期待値で表す。
$operations = @(
    @{ Command = 'docker build -f <root>/src/backends/node/Dockerfile -t kizamu-test-backend:<id> <root>'; Result = 'backend output' },
    @{ Command = 'docker build -f <root>/src/frontends/react/Dockerfile -t kizamu-test-frontend:<id> <root>'; Result = 'frontend output' },
    @{ Command = 'docker network create kizamu-test-<id>'; Result = 'network output' },
    @{ Command = 'docker create --name kizamu-test-backend-<id> --network kizamu-test-<id> --network-alias backend -e HOST=0.0.0.0 -e PORT=5213 kizamu-test-backend:<id>'; Result = 'create backend output' },
    @{ Command = 'docker start kizamu-test-backend-<id>'; Result = 'start backend output' },
    @{ Command = 'docker create --name kizamu-test-frontend-<id> --network kizamu-test-<id> -p 127.0.0.1::3000 -e PORT=3000 -e API_BASE_URL=http://backend:5213 kizamu-test-frontend:<id>'; Result = 'create frontend output' },
    @{ Command = 'docker start kizamu-test-frontend-<id>'; Result = 'start frontend output' },
    @{ Command = 'docker port kizamu-test-frontend-<id> 3000/tcp'; Result = '127.0.0.1:5321' }
)
$removeFrontend = 'docker rm -f kizamu-test-frontend-<id>'
$removeBackend = 'docker rm -f kizamu-test-backend-<id>'
$removeNetwork = 'docker network rm kizamu-test-<id>'
$removeFrontendImage = 'docker image rm kizamu-test-frontend:<id>'
$removeBackendImage = 'docker image rm kizamu-test-backend:<id>'
$logFrontend = 'docker logs kizamu-test-frontend-<id>'
$logBackend = 'docker logs kizamu-test-backend-<id>'
$removeAll = @($removeFrontend, $removeBackend, $removeNetwork, $removeFrontendImage, $removeBackendImage)

$httpChecks = @(
    @{
        Command = 'web http://127.0.0.1:5321/api/health 1'
        Response = @{ StatusCode = [int][System.Net.HttpStatusCode]::OK; Headers = @{ 'Content-Type' = 'application/json' }; Content = '{"status":"ok"}' }
        Error = '中継された正常性確認の応答が不正です。'
    },
    @{
        Command = 'web http://127.0.0.1:5321/ 5'
        Response = @{ StatusCode = [int][System.Net.HttpStatusCode]::OK; Headers = @{ 'Content-Type' = 'text/html' }; Content = '<title>Kizamu</title><script src="/assets/sample.js"></script>' }
        Error = 'Reactの画面が配信されませんでした。'
    },
    @{
        Command = 'web http://127.0.0.1:5321/assets/sample.js 5'
        Response = @{ StatusCode = [int][System.Net.HttpStatusCode]::OK; Headers = @{ 'Content-Type' = 'application/javascript' }; Content = 'sample' }
        Error = 'ReactのJavaScriptが配信されませんでした。'
    }
)

Expect-Path
foreach ($operation in $operations) { Expect-Call $operation.Command $operation.Result }
foreach ($check in $httpChecks) { Expect-Call $check.Command $check.Response }
foreach ($command in $removeAll) { Expect-Call $command 'cleanup output' }
$output = @(Invoke-Case 'Test-ReactNodeContainers.ps1')
if ($output -notcontains 'backend output' -or $output -notcontains 'frontend output' -or ($output -join ' ') -notlike '*Reactの画面とNode APIへの中継を確認しました。*' -or $output -contains 'cleanup output') {
    throw 'コンテナ確認の出力が異なります。'
}
Write-Output '検証用コンテナを起動し、既存のHTTP確認を実行した後、作成した全資源だけを逆順に破棄します。'

foreach ($case in @(
    @{ FailedIndex = 0; Error = 'Node APIイメージのビルドに失敗しました。'; Cleanup = @() },
    @{ FailedIndex = 1; Error = 'Reactイメージのビルドに失敗しました。'; Cleanup = @($removeBackendImage) },
    @{ FailedIndex = 2; Error = '検証用ネットワークを作成できませんでした。'; Cleanup = @($removeFrontendImage, $removeBackendImage) },
    @{ FailedIndex = 3; Error = 'Node APIコンテナを作成できませんでした。'; Cleanup = @($removeNetwork, $removeFrontendImage, $removeBackendImage) },
    @{ FailedIndex = 4; Error = 'Node APIコンテナを起動できませんでした。'; Cleanup = @($logBackend, $removeBackend, $removeNetwork, $removeFrontendImage, $removeBackendImage) },
    @{ FailedIndex = 5; Error = 'Reactコンテナを作成できませんでした。'; Cleanup = @($logBackend, $removeBackend, $removeNetwork, $removeFrontendImage, $removeBackendImage) },
    @{ FailedIndex = 6; Error = 'Reactコンテナを起動できませんでした。'; Cleanup = @($logFrontend, $logBackend) + $removeAll },
    @{ FailedIndex = 7; Error = 'Reactの公開ポートを取得できませんでした: bad port'; Result = 'bad port'; Cleanup = @($logFrontend, $logBackend) + $removeAll }
)) {
    Expect-Path
    for ($i = 0; $i -lt $case.FailedIndex; $i++) { Expect-Call $operations[$i].Command $operations[$i].Result }
    Expect-Call $operations[$case.FailedIndex].Command $case.Result -ExitCode 1
    foreach ($command in $case.Cleanup) { Expect-Call $command 'diagnostic' }
    Invoke-Case 'Test-ReactNodeContainers.ps1' -ExpectedError $case.Error
}
Write-Output '各資源の作成・起動・ポート取得の失敗時も、作成済みの資源だけをログ確認・破棄します。'

foreach ($failedCheck in $httpChecks) {
    Expect-Path
    foreach ($operation in $operations) { Expect-Call $operation.Command $operation.Result }
    foreach ($check in $httpChecks) {
        if ($check -eq $failedCheck) {
            $response = $check.Response.Clone()
            $response.StatusCode = [int][System.Net.HttpStatusCode]::NoContent
            Expect-Call $check.Command $response
            break
        }
        Expect-Call $check.Command $check.Response
    }
    foreach ($command in @($logFrontend, $logBackend) + $removeAll) { Expect-Call $command 'diagnostic' }
    Invoke-Case 'Test-ReactNodeContainers.ps1' -ExpectedError $failedCheck.Error
}
Write-Output '稼働確認・HTML・JavaScriptの各応答がHTTP OKでなければ、対応する失敗診断で停止します。'

if ($IsWindows) {
    foreach ($case in @(
        @{ Script = 'Build-ReactNodeImages.ps1'; Error = 'WSL内のパスを取得できませんでした。' },
        @{ Script = 'Test-ReactNodeContainers.ps1'; Error = 'WSL Ubuntuのパスを取得できませんでした。' }
    )) {
        Expect-Call 'wslpath <root>' -ExitCode 7
        Invoke-Case $case.Script -ExpectedError $case.Error
        Expect-Call 'wslpath <root>'
        Invoke-Case $case.Script -ExpectedError $case.Error
    }
    Write-Output 'パス変換が失敗または空出力の場合は各入口の診断で停止します。'
}
