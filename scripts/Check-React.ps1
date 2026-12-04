$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'FrontendCheck.ps1')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$api = New-ApiCheckServer -Root $root -Name 'API'
$vite = Join-Path $root 'node_modules/vite/bin/vite.js'
$frontend = @{
    File = 'node'
    Args = "`"$vite`" --strictPort"
    Dir = Join-Path $root 'src/frontends/typescript/react'
    Port = 5173
    Name = 'React'
}
Assert-CheckPortsAvailable -ApiPort $api.Port -FrontendPort $frontend.Port

$tsc = Join-Path $root 'node_modules/typescript/bin/tsc'
if (-not (Test-Path -LiteralPath $vite) -or -not (Test-Path -LiteralPath $tsc)) {
    throw 'npm依存関係が見つかりません。リポジトリルートで npm ci を実行してください。'
}

& dotnet build $api.Dir --nologo
if ($LASTEXITCODE -ne 0) { throw '業務APIのビルドに失敗しました。' }
& node $tsc --project (Join-Path $root 'src/domains/typescript/tsconfig.json')
if ($LASTEXITCODE -ne 0) { throw '共有Domainのビルドに失敗しました。' }

Invoke-FrontendCheck -Api $api -Frontend $frontend -LogPrefix 'kizamu-react-check-' -StopProcessTree -StartupFailureMessage {
    param($item, $process, $logs)

    Write-Host "$($item.Name) を起動できませんでした。"
    if ($process.HasExited) {
        Write-Host "終了コード: $($process.ExitCode)"
    }
    Get-Content -LiteralPath (Join-Path $logs "$($item.Name).err") -Tail 10 -ErrorAction SilentlyContinue | Write-Host
    "$($item.Name) を起動できませんでした。ポートと実行環境を確認してください。"
}
