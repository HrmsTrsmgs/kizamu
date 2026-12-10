$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/Wait-HealthEndpoint.ps1')

<#
.SYNOPSIS
指定した応答列でヘルス確認を実行し、結果と要求・待機順序を期待値と比較します。
.PARAMETER Name
成功表示と診断でケースを区別する名前。
.PARAMETER Process
実際の終了状態を確認するテスト用プロセス。
.PARAMETER Responses
代役が受け取るHTTP状態または例外・終了の条件の配列。
.PARAMETER Ready
対象が稼働確認に成功するかの期待値。
.PARAMETER Expected
HTTP要求と待機の順に対応する期待イベント列。
.OUTPUTS
System.String
成功時の検証ケース名。
.NOTES
実HTTP要求および待機は代役へ置き換え、観測結果の不一致を例外とします。
#>
function Assert-HealthCheck {
    param([string]$Name, [System.Diagnostics.Process]$Process, [object[]]$Responses, [bool]$Ready, [string[]]$Expected)

    $events = [System.Collections.Generic.List[string]]::new()
    $responsesInOrder = [System.Collections.Generic.Queue[object]]::new($Responses)

    <#
    .SYNOPSIS
    実通信を行わず、HTTP要求とタイムアウトを記録し、次の応答条件を再現します。
    .PARAMETER Uri
    元の要求先URL。代役で実際の通信は行いません。
    .PARAMETER TimeoutSec
    記録して比較するタイムアウト秒数。
    .OUTPUTS
    System.Collections.Hashtable
    正常・異常応答のHTTP状態コード。
    .NOTES
    指定の条件に応じて接続例外またはテスト用プロセスの終了を再現します。
    #>
    function Invoke-WebRequest {
        param([string]$Uri, [int]$TimeoutSec)
        $events.Add("request:$TimeoutSec")
        $status = $responsesInOrder.Dequeue()
        if ($status -eq 'error') { throw 'Connection unavailable' }
        if ($status -eq 'exit') {
            $Process.Kill()
            $Process.WaitForExit()
            $status = [int][System.Net.HttpStatusCode]::NoContent
        }
        @{ StatusCode = $status }
    }

    <#
    .SYNOPSIS
    実際に待機せず、ヘルス確認が要求した再試行間隔を記録します。
    .PARAMETER Milliseconds
    記録して比較する待機時間（ミリ秒）。
    #>
    function Start-Sleep {
        param([int]$Milliseconds)
        $events.Add("wait:$Milliseconds")
    }

    $actual = Wait-HealthEndpoint -Process $Process -Uri 'http://localhost/api/health'
    if ($actual -ne $Ready -or ($events -join ',') -cne ($Expected -join ',')) {
        throw "$Name failed. Expected ready=$Ready, events=$($Expected -join ','). Got ready=$actual, events=$($events -join ',')."
    }
    Write-Output "$Name passed."
}

<#
.SYNOPSIS
すでに終了した子プロセスを対象とする条件を用意します。
.OUTPUTS
System.Diagnostics.Process
正常終了済みのテスト用プロセス。
.NOTES
呼び出し元でハンドルを解放します。
#>
function New-ExitedTestProcess {
    Start-Process -FilePath 'cmd.exe' -ArgumentList '/c exit 0' -WindowStyle Hidden -PassThru -Wait
}

<#
.SYNOPSIS
実際に動作中のテスト用プロセスを起動し、検証処理から終了状態を操作できるようにします。
.PARAMETER Test
動作中のプロセスを受け取る検証処理。
.OUTPUTS
System.Object
テスト処理の出力。
.NOTES
検証終了時は残っているテスト用プロセスを停止し、ハンドルを解放します。
#>
function Invoke-WithRunningTestProcess([scriptblock]$Test) {
    $runningProcess = Start-Process -FilePath (Get-Process -Id $PID).Path -ArgumentList '-NoProfile -NonInteractive -Command "Start-Sleep -Seconds 60"' -WindowStyle Hidden -PassThru
    try {
        & $Test $runningProcess
    } finally {
        if (-not $runningProcess.HasExited) { $runningProcess.Kill(); $runningProcess.WaitForExit() }
        $runningProcess.Dispose()
    }
}

<#
.SYNOPSIS
正常応答、応答失敗、プロセス終了と試行上限の各条件で待機の契約を検証します。
.OUTPUTS
System.String
各ケースが成功したことを示す結果。
.NOTES
検証後に観測用のプロセスハンドルを解放します。
#>
function Test-HealthEndpoint {
    $running = [System.Diagnostics.Process]::GetCurrentProcess()
    $exited = $null
    try {
        $exited = New-ExitedTestProcess
        Assert-HealthCheck 'HTTP OK を受け取ると直ちに成功します' $running @([int][System.Net.HttpStatusCode]::OK) $true @('request:1')
        Assert-HealthCheck 'HTTP No Content を受け取ると待ってから再試行します' $running @([int][System.Net.HttpStatusCode]::NoContent, [int][System.Net.HttpStatusCode]::OK) $true @('request:1', 'wait:500', 'request:1')
        Assert-HealthCheck '接続に失敗すると待ってから再試行します' $running @('error', [int][System.Net.HttpStatusCode]::OK) $true @('request:1', 'wait:500', 'request:1')
        Assert-HealthCheck 'プロセスが終了済みなら直ちに失敗します' $exited @() $false @()

        Invoke-WithRunningTestProcess {
            param([System.Diagnostics.Process]$ExitsDuringRequest)
            Assert-HealthCheck '確認の応答を待つ間にプロセスが終了した場合は待機しません' $ExitsDuringRequest @('exit') $false @('request:1')
        }

        $attempts = @('request:1', 'wait:500') * 59 + 'request:1'
        Assert-HealthCheck '60回目まで HTTP OK が来なければ最後の待機なしで失敗します' $running (@([int][System.Net.HttpStatusCode]::NoContent) * 60) $false $attempts
    } finally {
        if ($exited) { $exited.Dispose() }
        $running.Dispose()
    }
}

Test-HealthEndpoint
