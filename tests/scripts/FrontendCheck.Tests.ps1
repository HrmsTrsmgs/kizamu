$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/FrontendCheck.ps1')

<#
.SYNOPSIS
ログを生成する子プロセスを検証できるよう、一時作業ディレクトリとログパスを用意します。
.PARAMETER Test
起動設定と標準出力・標準エラーのログパスを受け取る検証処理。
.OUTPUTS
System.Object
テスト処理の出力。
.NOTES
処理後は一時ログとディレクトリを片付けます。子プロセスの終了・解放は検証処理が行います。
#>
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

<#
.SYNOPSIS
起動先の作業ディレクトリ、プロセスの終了コード、標準出力・標準エラーのログを照合します。
.OUTPUTS
System.String
検証成功時の仕様説明。
.NOTES
期待と異なる場合は例外とし、成否にかかわらず起動したプロセスのハンドルを解放します。
#>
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

<#
.SYNOPSIS
片方だけが使用中の二つの一時ポートを用意し、起動可否の検証を実行します。
.PARAMETER Test
使用中リスナー、使用中ポート、解放した別ポートを受け取る検証処理。
.OUTPUTS
System.Object
テスト処理の出力。
.NOTES
二つのテスト用リスナーは成功・失敗のどちらでも解除します。
#>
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

<#
.SYNOPSIS
APIとフロントエンドのどちらかのポート使用中は起動を拒否し、双方が空なら許可することを検証します。
.OUTPUTS
System.String
検証成功時の各仕様の説明。
.NOTES
期待と異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
実際のブラウザー起動や入力待ちをせず、画面表示先と完了入力の要求を観測する検証処理を実行します。
.PARAMETER Test
画面起動と完了入力を観測する領域を受け取る検証処理。
.OUTPUTS
System.Object
テスト処理の出力。
#>
function Invoke-WithManualCheckFixture([scriptblock]$Test) {
    $manualCheck = @{ OpenedUri = $null; WaitedForInput = $false }

    <#
    .SYNOPSIS
    画面を開くコマンドの代役として、ブラウザーへ渡すURIを記録します。
    .PARAMETER FilePath
    画面表示に指定されたコマンド。
    .PARAMETER ArgumentList
    画面として開くURI。
    .PARAMETER WindowStyle
    元のプロセス起動へ渡す表示方式。代役では使用しません。
    .NOTES
    指定した画面起動コマンド以外の場合は例外とします。
    #>
    function Start-Process {
        param([string]$FilePath, [string]$ArgumentList, [string]$WindowStyle)
        if ($FilePath -ne 'explorer.exe') { throw '画面の起動先が異なります。' }
        $manualCheck.OpenedUri = $ArgumentList
    }
    <#
    .SYNOPSIS
    実際の入力待ちをせず、確認完了の入力を要求したことを記録します。
    .PARAMETER Prompt
    元の入力待ちへ渡された案内文。代役では表示しません。
    #>
    function Read-Host {
        param([string]$Prompt)
        $manualCheck.WaitedForInput = $true
    }

    & $Test $manualCheck
}

<#
.SYNOPSIS
指定したURLを開くよう要求し、手動確認の完了入力を要求することを検証します。
.OUTPUTS
System.String
検証成功時の仕様説明。
.NOTES
期待と異なる場合は例外とします。
#>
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
