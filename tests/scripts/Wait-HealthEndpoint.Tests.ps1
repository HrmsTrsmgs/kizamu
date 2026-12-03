$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/Wait-HealthEndpoint.ps1')

function Assert-HealthCheck {
    param([string]$Name, [System.Diagnostics.Process]$Process, [object[]]$Responses, [bool]$Ready, [string[]]$Expected)

    $events = [System.Collections.Generic.List[string]]::new()
    $responsesInOrder = [System.Collections.Generic.Queue[object]]::new($Responses)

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

function New-ExitedTestProcess {
    Start-Process -FilePath 'cmd.exe' -ArgumentList '/c exit 0' -WindowStyle Hidden -PassThru -Wait
}

function Invoke-WithRunningTestProcess([scriptblock]$Test) {
    $runningProcess = Start-Process -FilePath (Get-Process -Id $PID).Path -ArgumentList '-NoProfile -NonInteractive -Command "Start-Sleep -Seconds 60"' -WindowStyle Hidden -PassThru
    try {
        & $Test $runningProcess
    } finally {
        if (-not $runningProcess.HasExited) { $runningProcess.Kill(); $runningProcess.WaitForExit() }
        $runningProcess.Dispose()
    }
}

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
