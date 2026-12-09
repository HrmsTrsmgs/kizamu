$ErrorActionPreference = 'Stop'

if (-not $IsWindows) {
    throw 'このテストはWindowsのPowerShell 7で実行してください。'
}

$calls = [System.Collections.Generic.List[object]]::new()
$state = @{ FailPath = $false; FailDocker = $false }
<#
.SYNOPSIS
WSLの呼び出し引数を記録し、パス変換またはCompose操作の結果を再現します。
.OUTPUTS
System.String
パス変換時はテスト用のComposeパス、それ以外は固定の標準出力。
.NOTES
終了コードにはArrange-ComposeResultで指定した失敗条件を反映します。
#>
function Invoke-FakeWsl {
    $calls.Add(@($args))
    if ($args -contains 'wslpath') {
        $global:LASTEXITCODE = [int]$state.FailPath
        '/mnt/c/kizamu/compose.yaml'
    } else {
        $global:LASTEXITCODE = [int]$state.FailDocker
        'mock compose output'
    }
}
Set-Alias -Name wsl.exe -Value Invoke-FakeWsl -Scope Local -Force

<#
.SYNOPSIS
次のCompose検証用に直前の呼び出し履歴を初期化し、二つの操作の終了状態を指定します。
.PARAMETER FailPath
パス変換を異常終了させる場合はtrue。
.PARAMETER FailDocker
Compose操作を異常終了させる場合はtrue。
#>
function Arrange-ComposeResult([bool]$FailPath = $false, [bool]$FailDocker = $false) {
    $calls.Clear()
    $state.FailPath = $FailPath
    $state.FailDocker = $FailDocker
}

foreach ($case in @(
    @{ Script = 'Start-Docker.ps1'; Command = 'up -d' },
    @{ Script = 'Build-Docker.ps1'; Command = 'build' },
    @{ Script = 'Stop-Docker.ps1'; Command = 'down' }
)) {
    $scriptPath = Join-Path $PSScriptRoot "../../scripts/$($case.Script)"
    if (-not (Test-Path $scriptPath)) {
        throw "$($case.Script) が存在しません。"
    }
    Arrange-ComposeResult
    $output = & $scriptPath -Distribution 'Ubuntu-Test'
    if ($output -cne 'mock compose output') { throw 'Composeの標準出力が保持されていません。' }

    if ($calls.Count -ne 2) {
        throw "WSLの呼び出し回数が期待と異なります: $($calls.Count)"
    }
    if (($calls[0] -join ' ') -notmatch '^--distribution Ubuntu-Test --exec wslpath -a .+compose\.yaml$') {
        throw "Composeパスの変換呼び出しが期待と異なります: $($calls[0] -join ' ')"
    }
    $expected = "--distribution Ubuntu-Test --user root --exec docker compose -f /mnt/c/kizamu/compose.yaml $($case.Command)"
    if (($calls[1] -join ' ') -ne $expected) {
        throw "Compose呼び出しが期待と異なります: $($calls[1] -join ' ')"
    }
}

Arrange-ComposeResult
& (Join-Path $PSScriptRoot '../../scripts/Start-Docker.ps1') | Out-Null
if (($calls[1] -join ' ') -cne '--distribution Ubuntu --user root --exec docker compose -f /mnt/c/kizamu/compose.yaml up -d') {
    throw '既定のWSLディストリビューションが異なります。'
}

foreach ($case in @(
    @{ Script = 'Start-Docker.ps1'; Error = 'Dockerコンテナーの起動に失敗しました。' },
    @{ Script = 'Build-Docker.ps1'; Error = 'Dockerイメージのビルドに失敗しました。' },
    @{ Script = 'Stop-Docker.ps1'; Error = 'Dockerコンテナーの停止に失敗しました。' }
)) {
    $scriptPath = Join-Path $PSScriptRoot "../../scripts/$($case.Script)"
    foreach ($failPath in @($false, $true)) {
        Arrange-ComposeResult -FailPath:$failPath -FailDocker:(-not $failPath)
        $failure = $null
        try { & $scriptPath -Distribution 'Ubuntu-Test' | Out-Null }
        catch { $failure = $_.Exception.Message }
        $expectedError = if ($failPath) { 'Composeファイルのパスを変換できませんでした。' } else { $case.Error }
        $expectedCount = if ($failPath) { 1 } else { 2 }
        if ($failure -cne $expectedError -or $calls.Count -ne $expectedCount) {
            throw 'Composeの失敗時に期待する診断または停止位置が異なります。'
        }
    }
}
Write-Output 'Composeの3入口は既定・指定ディストリビューション、root実行、標準出力と失敗時の診断を維持します。'
