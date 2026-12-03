$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/FrontendCheck.ps1')

function Invoke-WithLoggedProcessFixture([scriptblock]$Test) {
    $logs = [IO.Directory]::CreateTempSubdirectory('kizamu-logged-process-test-')
    $workingDirectory = $null
    $outputFile = $null
    $errorFile = $null
    try {
        $workingDirectory = $logs.CreateSubdirectory('working')
        $outputFile = Join-Path $logs.FullName 'example.out'
        $errorFile = Join-Path $logs.FullName 'example.err'
        $processOptions = @{
            FilePath = (Get-Process -Id $PID).Path
            ArgumentList = '-NoProfile -NonInteractive -Command "[Console]::WriteLine([Environment]::CurrentDirectory); [Console]::Error.WriteLine(''diagnostic''); exit 7"'
            WorkingDirectory = $workingDirectory.FullName
            LogDirectory = $logs.FullName
            Name = 'example'
        }
        & $Test $processOptions $outputFile $errorFile
    } finally {
        if ($outputFile) { [IO.File]::Delete($outputFile) }
        if ($errorFile) { [IO.File]::Delete($errorFile) }
        if ($workingDirectory) { $workingDirectory.Delete() }
        $logs.Delete()
    }
}

function Test-LoggedCheckServer {
    Invoke-WithLoggedProcessFixture {
        param($ProcessOptions, [string]$OutputFile, [string]$ErrorFile)

        $process = $null
        try {
            $process = Start-LoggedCheckServer @ProcessOptions
            $process.WaitForExit()

            if ($process.ExitCode -ne 7) { throw '起動したプロセスの終了コードを取得できません。' }
            if (([IO.File]::ReadAllText($OutputFile).TrimEnd()) -ne $ProcessOptions.WorkingDirectory) { throw '子プロセスの作業ディレクトリが標準出力に記録されていません。' }
            if (([IO.File]::ReadAllText($ErrorFile).TrimEnd()) -cne 'diagnostic') { throw '標準エラーの内容が一致しません。' }
            Write-Output '指定した作業ディレクトリで起動し、終了コードと名前別の標準出力・標準エラーを取得できます。'
        } finally {
            if ($process) { $process.Dispose() }
        }
    }
}

function Invoke-WithOccupiedPort([scriptblock]$Test) {
    $busyListener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    $otherListener = [System.Net.Sockets.TcpListener]::new([System.Net.IPAddress]::Loopback, 0)
    try {
        $busyListener.Start()
        $otherListener.Start()
        $busyPort = $busyListener.LocalEndpoint.Port
        $otherPort = $otherListener.LocalEndpoint.Port
        $otherListener.Stop()

        & $Test $busyListener $busyPort $otherPort
    } finally {
        $busyListener.Stop()
        $otherListener.Stop()
    }
}

function Test-CheckPortsAvailable {
    Invoke-WithOccupiedPort {
        param([System.Net.Sockets.TcpListener]$BusyListener, [int]$BusyPort, [int]$OtherPort)

        foreach ($ports in @(
            @{ ApiPort = $BusyPort; FrontendPort = $OtherPort },
            @{ ApiPort = $OtherPort; FrontendPort = $BusyPort }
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

        $BusyListener.Stop()
        Assert-CheckPortsAvailable -ApiPort $BusyPort -FrontendPort $OtherPort
        Write-Output '両方の指定ポートが空いていれば起動を許可します。'
    }
}

# 実際のブラウザーを開かず、表示したURLと完了入力を待ったことを記録する。
function Invoke-WithManualCheckFixture([scriptblock]$Test) {
    $manualCheck = @{ OpenedUri = $null; WaitedForInput = $false }

    function Start-Process {
        param([string]$FilePath, [string]$ArgumentList, [string]$WindowStyle)
        if ($FilePath -ne 'explorer.exe') { throw '画面の起動先が異なります。' }
        $manualCheck.OpenedUri = $ArgumentList
    }
    function Read-Host {
        param([string]$Prompt)
        $manualCheck.WaitedForInput = $true
    }

    & $Test $manualCheck
}

function Test-ShowFrontendForManualCheck {
    Invoke-WithManualCheckFixture {
        param($ManualCheck)

        Show-FrontendForManualCheck -Uri 'http://localhost:5214'
        if ($ManualCheck.OpenedUri -ne 'http://localhost:5214' -or -not $ManualCheck.WaitedForInput) {
            throw '指定したURLを開き、画面確認の完了入力を待ちません。'
        }
        Write-Output '指定したURLを開き手動確認の完了入力を待ちます。'
    }
}

Test-LoggedCheckServer
Test-CheckPortsAvailable
Test-ShowFrontendForManualCheck
