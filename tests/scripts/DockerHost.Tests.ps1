#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/Docker.ps1')

$calls = [Collections.Generic.List[object]]::new()
$exchange = @{ Output = @(); ExitCode = 0 }

<#
.SYNOPSIS
起動先・引数・標準入力を記録し、設定済みのCLI出力を返します。
.PARAMETER Command
呼び出されたCLIの名前。
.PARAMETER Arguments
このCLI呼び出しが受け取った引数列。
.PARAMETER InputLines
標準入力から受け取ったテスト用入力の配列。
.OUTPUTS
System.Object
Arrange-DockerReplyで指定した標準出力。
.NOTES
終了コードはパイプラインに返さず、グローバルなLASTEXITCODEに設定します。
#>
function Invoke-RecordedCall([string]$Command, [object[]]$Arguments, [object[]]$InputLines) {
    $calls.Add(@{ Command = $Command; Arguments = $Arguments; Input = $InputLines })
    $global:LASTEXITCODE = $exchange.ExitCode
    $exchange.Output
}
<#
.SYNOPSIS
実際のWSLを起動せず、WSLとして受け取った引数とパイプライン入力を記録します。
.OUTPUTS
System.Object
観測した呼び出しに設定された応答。
#>
function Invoke-RecordingWsl {
    Invoke-RecordedCall -Command 'wsl.exe' -Arguments @($args) -InputLines @($input)
}
<#
.SYNOPSIS
実際のDockerを起動せず、ネイティブDockerとして受け取った引数とパイプライン入力を記録します。
.OUTPUTS
System.Object
観測した呼び出しに設定された応答。
#>
function Invoke-RecordingDocker {
    Invoke-RecordedCall -Command 'docker' -Arguments @($args) -InputLines @($input)
}
Set-Alias -Name wsl.exe -Value Invoke-RecordingWsl -Scope Local -Force
Set-Alias -Name docker -Value Invoke-RecordingDocker -Scope Local -Force

<#
.SYNOPSIS
次の検証に備え、直前のCLI呼び出し履歴を初期状態に戻します。
#>
function Arrange-EmptyCallHistory {
    $calls.Clear()
}

<#
.SYNOPSIS
次のCLI呼び出しに返す出力と終了状態を指定します。
.PARAMETER Output
代役のCLIから返す標準出力の行。
.PARAMETER ExitCode
代役が返す終了コード。省略時は0。
#>
function Arrange-DockerReply([object[]]$Output, [int]$ExitCode = 0) {
    $exchange.Output = $Output
    $exchange.ExitCode = $ExitCode
}

<#
.SYNOPSIS
CLIを一度だけ呼び出し、実行先・引数・標準入力を期待どおりに渡したことを検証します。
.PARAMETER Command
期待するCLIの名前。
.PARAMETER Arguments
順番と内容を比較する期待引数列。
.PARAMETER InputLines
期待する標準入力。省略時は入力なし。
.NOTES
呼び出し回数や伝達した値の不一致を例外として報告します。
#>
function Assert-SingleCall([string]$Command, [string[]]$Arguments, [string[]]$InputLines = @()) {
    if ($calls.Count -ne 1) { throw 'CLIの呼び出し回数が異なります。' }
    $call = $calls[0]
    if ($call.Command -cne $Command -or ($call.Arguments | ConvertTo-Json -Compress) -cne ($Arguments | ConvertTo-Json -Compress)) {
        throw "起動先またはCLI引数が異なります。期待: $Command $Arguments / 実際: $($call.Command) $($call.Arguments)"
    }
    if (($call.Input | ConvertTo-Json -Compress) -cne ($InputLines | ConvertTo-Json -Compress)) { throw '標準入力が異なります。' }
}

$windowsPath = 'C:\path with spaces\repo'
$windowsHostOptions = @{ Distribution = 'FixtureLinux'; IsWindowsHost = $true }
$nativeHostOptions = @{ Distribution = 'IgnoredOnNative'; IsWindowsHost = $false }
$windowsHost = New-DockerHost @windowsHostOptions
$rootHost = New-DockerHost @windowsHostOptions -RunAsRoot

Arrange-DockerReply @('/mnt/c/path with spaces/repo')
if ((Resolve-DockerPath -DockerHost $windowsHost -Path $windowsPath -FailureMessage 'conversion failed' -RequirePath) -cne '/mnt/c/path with spaces/repo') {
    throw 'Windowsのパス変換結果が異なります。'
}
Assert-SingleCall 'wsl.exe' @('-d', 'FixtureLinux', '--', 'wslpath', '-a', 'C:/path with spaces/repo')

Arrange-EmptyCallHistory
Arrange-DockerReply @('line one', 'line two') 9
$output = @(Invoke-DockerCommand $windowsHost @('build', '-f', '/mnt/c/path with spaces/repo/Dockerfile', '-t', 'fixture:tag'))
if ($LASTEXITCODE -ne 9 -or ($output -join ',') -cne 'line one,line two') { throw 'WSLの出力または終了コードが伝わりません。' }
Assert-SingleCall 'wsl.exe' @('-d', 'FixtureLinux', '--', 'docker', 'build', '-f', '/mnt/c/path with spaces/repo/Dockerfile', '-t', 'fixture:tag')

Arrange-EmptyCallHistory
Arrange-DockerReply @('mock login')
$output = @('first-line', 'second-line') | Invoke-DockerCommand $windowsHost @('--config', '/tmp/auth dir', 'login', 'fixture.invalid', '--password-stdin')
if ($LASTEXITCODE -ne 0 -or $output -cne 'mock login') { throw '標準入力を使うWSL呼び出しの結果が異なります。' }
Assert-SingleCall 'wsl.exe' @('-d', 'FixtureLinux', '--', 'docker', '--config', '/tmp/auth dir', 'login', 'fixture.invalid', '--password-stdin') @('first-line', 'second-line')
Write-Output '通常のWSL Dockerはパスのスラッシュ変換、引数、標準入力・出力、終了コードを保ちます。'

Arrange-EmptyCallHistory
Arrange-DockerReply @('/mnt/c/path with spaces/repo/compose.yaml')
$output = Resolve-DockerPath -DockerHost $rootHost -Path "$windowsPath\compose.yaml" -FailureMessage 'compose conversion failed'
if ($output -cne '/mnt/c/path with spaces/repo/compose.yaml') { throw 'Composeファイルのパス変換結果が異なります。' }
Assert-SingleCall 'wsl.exe' @('--distribution', 'FixtureLinux', '--exec', 'wslpath', '-a', "$windowsPath\compose.yaml")
Arrange-EmptyCallHistory
Arrange-DockerReply @('compose output')
$output = Invoke-DockerCommand $rootHost @('compose', '-f', '/mnt/c/path with spaces/repo/compose.yaml', 'up', '-d')
if ($output -cne 'compose output') { throw 'Composeの標準出力が異なります。' }
Assert-SingleCall 'wsl.exe' @('--distribution', 'FixtureLinux', '--user', 'root', '--exec', 'docker', 'compose', '-f', '/mnt/c/path with spaces/repo/compose.yaml', 'up', '-d')
Write-Output 'Composeは従来のパス引数とrootユーザーを保ちます。'

foreach ($runAsRoot in @($false, $true)) {
    Arrange-EmptyCallHistory
    $nativeHost = New-DockerHost @nativeHostOptions -RunAsRoot:$runAsRoot
    Arrange-DockerReply @('native output') 11
    $global:LASTEXITCODE = 11
    if ((Resolve-DockerPath -DockerHost $nativeHost -Path '/fixture dir/repo' -FailureMessage 'conversion failed' -RequirePath) -cne '/fixture dir/repo' -or $calls.Count -ne 0) {
        throw 'ネイティブ実行時にパスが変換されました。'
    }
    $output = Invoke-DockerCommand $nativeHost @('build', '-f', '/fixture dir/repo/Dockerfile', '-t', 'fixture:tag')
    if ($LASTEXITCODE -ne 11 -or $output -cne 'native output') { throw 'ネイティブDockerの出力または終了コードが異なります。' }
    Assert-SingleCall 'docker' @('build', '-f', '/fixture dir/repo/Dockerfile', '-t', 'fixture:tag')
    Arrange-EmptyCallHistory
    Arrange-DockerReply @('native output')
    $output = 'fixture-input' | Invoke-DockerCommand $nativeHost @('login', 'fixture.invalid', '--password-stdin')
    if ($LASTEXITCODE -ne 0 -or $output -cne 'native output') { throw 'ネイティブDockerの標準入力を使う呼び出しの結果が異なります。' }
    Assert-SingleCall 'docker' @('login', 'fixture.invalid', '--password-stdin') @('fixture-input')
}
Write-Output '非Windowsでは変換もWSL呼び出しも行わず、ネイティブDockerへ引数・標準入力を渡します。'

foreach ($case in @(
    @{ ExitCode = 4; Output = @('/some/path'); RequirePath = $false; Failure = 'path failed' },
    @{ ExitCode = 4; Output = @('/some/path'); RequirePath = $true; Failure = 'path failed' },
    @{ ExitCode = 0; Output = @(); RequirePath = $true; Failure = 'path failed' },
    @{ ExitCode = 0; Output = @(); RequirePath = $false; Failure = $null }
)) {
    Arrange-EmptyCallHistory
    Arrange-DockerReply $case.Output $case.ExitCode
    $failure = $null
    $output = @()
    try {
        $output = @(Resolve-DockerPath -DockerHost $windowsHost -Path $windowsPath -FailureMessage 'path failed' -RequirePath:$case.RequirePath)
    } catch {
        $failure = $_.Exception.Message
    }
    if ($failure -cne $case.Failure -or $output.Count -ne 0) { throw 'パス変換失敗時の契約が異なります。' }
    Assert-SingleCall 'wsl.exe' @('-d', 'FixtureLinux', '--', 'wslpath', '-a', 'C:/path with spaces/repo')
}
Write-Output 'パス変換の異常終了と空出力を区別し、各入口から指定された診断を返します。'
