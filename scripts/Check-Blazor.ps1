$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$api = Join-Path $root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
$frontend = Join-Path $root 'src/frontends/blazor/Kizamu.Frontend.Blazor.Server'
$ports = [System.Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port
if (($ports -contains 5213) -or ($ports -contains 5214)) {
    throw 'ポート5213または5214が使用中です。既存のサーバーを停止してから実行してください。'
}

& dotnet build $api --nologo
if ($LASTEXITCODE -ne 0) { throw "ビルドに失敗しました: $api" }

$processes = @()
$logs = Join-Path ([System.IO.Path]::GetTempPath()) ("kizamu-check-" + [guid]::NewGuid())
New-Item -ItemType Directory -Path $logs | Out-Null
try {
    foreach ($item in @(
        @{ Dir = $api; Command = 'bin/Debug/net10.0/Kizamu.Backend.AspNetCore.Api.dll --urls http://localhost:5213 --environment Development'; Check = 'http://localhost:5213/api/health'; Name = 'api' },
        @{ Dir = $frontend; Command = 'watch --non-interactive --disable-build-servers --no-launch-profile -- --urls http://localhost:5214 --environment Development'; Check = 'http://localhost:5214/api/health'; Name = 'frontend' }
    )) {
        $process = Start-Process -FilePath 'dotnet' -ArgumentList $item.Command -WorkingDirectory $item.Dir -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $logs "$($item.Name).out") -RedirectStandardError (Join-Path $logs "$($item.Name).err")
        $processes += $process
        $ready = $false
        for ($i = 0; $i -lt 120; $i++) {
            if ($process.HasExited) { break }
            try {
                $response = Invoke-WebRequest -Uri $item.Check -UseBasicParsing -TimeoutSec 1
                if ($response.StatusCode -eq 200) { $ready = $true; break }
            } catch { Start-Sleep -Milliseconds 500 }
        }
        if (-not $ready) {
            Get-Content (Join-Path $logs "$($item.Name).out"), (Join-Path $logs "$($item.Name).err") -ErrorAction SilentlyContinue | Write-Host
            throw "$($item.Name) を起動できませんでした。"
        }
    }
    Write-Host 'ブラウザーが開かない場合は http://localhost:5214 を開いてください。'
    Write-Host '記録はメモリ上に保存され、スクリプトの終了時に失われます。'
    Start-Process -FilePath 'explorer.exe' -ArgumentList 'http://localhost:5214' -WindowStyle Hidden
    Read-Host '画面と記録操作の確認を終えたらEnterを押してください' | Out-Null
} finally {
    foreach ($process in $processes) {
        if (-not $process.HasExited) { $process.Kill($true); $process.WaitForExit() }
        $process.Dispose()
    }
    for ($attempt = 1; ; $attempt++) {
        try {
            Remove-Item -LiteralPath $logs -Recurse -Force -ErrorAction Stop
            break
        } catch [System.IO.IOException] {
            if ($attempt -eq 10) { throw }
            Start-Sleep -Milliseconds 250
        }
    }
}
