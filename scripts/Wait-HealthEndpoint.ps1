<#
.SYNOPSIS
検証用サーバーのHTTP正常応答が確認できるまで待ちます。
.PARAMETER Process
監視対象のサーバープロセス。
.PARAMETER Uri
正常応答を確認するヘルスエンドポイントのURL。
.OUTPUTS
System.Boolean
HTTP OKを受け取ればtrue、プロセスの終了または確認回数の上限到達時はfalse。
.NOTES
最大60回試行します。各要求のタイムアウトは1秒で、プロセスが動作中の失敗後は次の試行まで0.5秒待ちます。
#>
function Wait-HealthEndpoint {
    param(
        [System.Diagnostics.Process]$Process,
        [string]$Uri
    )

    $maxAttempts = 60
    for ($attempt = 1; $attempt -le $maxAttempts; $attempt++) {
        if ($Process.HasExited) { return $false }
        try {
            $response = Invoke-WebRequest -Uri $Uri -TimeoutSec 1
            if ($response.StatusCode -eq [int][System.Net.HttpStatusCode]::OK) { return $true }
        } catch {
            # The endpoint may still be starting.
        }
        if ($attempt -lt $maxAttempts -and -not $Process.HasExited) {
            Start-Sleep -Milliseconds 500
        }
    }
    return $false
}
