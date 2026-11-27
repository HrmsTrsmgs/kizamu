$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/FrontendCheck.ps1')

$logs = [IO.Directory]::CreateTempSubdirectory('kizamu-logged-process-test-')
$workingDirectory = $logs.CreateSubdirectory('working')
$outputFile = Join-Path $logs.FullName 'example.out'
$errorFile = Join-Path $logs.FullName 'example.err'
$process = $null
try {
    $processOptions = @{
        FilePath = (Get-Process -Id $PID).Path
        ArgumentList = '-NoProfile -NonInteractive -Command "[Console]::WriteLine([Environment]::CurrentDirectory); [Console]::Error.WriteLine(''diagnostic''); exit 7"'
        WorkingDirectory = $workingDirectory.FullName
        LogDirectory = $logs.FullName
        Name = 'example'
    }

    $process = Start-LoggedCheckServer @processOptions
    $process.WaitForExit()

    if ($process.ExitCode -ne 7) { throw '起動したプロセスの終了コードを取得できません。' }
    if (([IO.File]::ReadAllText($outputFile).TrimEnd()) -ne $workingDirectory.FullName) { throw '子プロセスの作業ディレクトリが標準出力に記録されていません。' }
    if (([IO.File]::ReadAllText($errorFile).TrimEnd()) -cne 'diagnostic') { throw '標準エラーの内容が一致しません。' }
    Write-Output '指定した作業ディレクトリで起動し、終了コードと名前別の標準出力・標準エラーを取得できます。'
} finally {
    if ($process) { $process.Dispose() }
    [IO.File]::Delete($outputFile)
    [IO.File]::Delete($errorFile)
    $workingDirectory.Delete()
    $logs.Delete()
}

$busyListener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
$otherListener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
try {
    $busyListener.Start()
    $otherListener.Start()
    $busyPort = $busyListener.LocalEndpoint.Port
    $otherPort = $otherListener.LocalEndpoint.Port
    $otherListener.Stop()

    foreach ($ports in @(
        @{ ApiPort = $busyPort; FrontendPort = $otherPort },
        @{ ApiPort = $otherPort; FrontendPort = $busyPort }
    )) {
        $failure = $null
        try {
            Assert-CheckPortsAvailable @ports
        } catch {
            $failure = $_.Exception.Message
        }

        if ($failure -notlike "*ポート$($ports.ApiPort)または$($ports.FrontendPort)が使用中です。*") {
            throw '指定したAPIまたはフロントエンドのポートが使用中でも中断しません。'
        }
    }
    Write-Output 'APIとフロントエンドのどちらの指定ポートが使用中でも起動を拒否します。'

    $busyListener.Stop()
    Assert-CheckPortsAvailable -ApiPort $busyPort -FrontendPort $otherPort
    Write-Output '両方の指定ポートが空いていれば起動を許可します。'
} finally {
    $busyListener.Stop()
    $otherListener.Stop()
}


$openedUri = $null
$waitedForInput = $false
function Start-Process {
    param([string]$FilePath, [string]$ArgumentList, [string]$WindowStyle)
    if ($FilePath -ne 'explorer.exe') { throw '画面の起動先が異なります。' }
    $script:openedUri = $ArgumentList
}
function Read-Host {
    param([string]$Prompt)
    $script:waitedForInput = $true
}

Show-FrontendForManualCheck -Uri 'http://localhost:5214'
if ($openedUri -ne 'http://localhost:5214' -or -not $waitedForInput) {
    throw '指定したURLを開き、画面確認の完了入力を待ちません。'
}
Write-Output '指定したURLを開き手動確認の完了入力を待ちます。'
