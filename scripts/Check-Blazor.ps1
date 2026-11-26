$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'FrontendCheck.ps1')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$api = New-ApiCheckServer -Root $root -Name 'api'
$directory = Join-Path $root 'src/frontends/blazor/Kizamu.Frontend.Blazor.Server'
$frontend = New-DotnetCheckServer -Directory $directory -DllName 'Kizamu.Frontend.Blazor.Server.dll' -Port 5214 -Name 'frontend'
Assert-CheckPortsAvailable -ApiPort $api.Port -FrontendPort $frontend.Port

foreach ($project in @($api.Dir, $frontend.Dir)) {
    & dotnet build $project --nologo
    if ($LASTEXITCODE -ne 0) { throw "ビルドに失敗しました: $project" }
}

Invoke-FrontendCheck -Api $api -Frontend $frontend -LogPrefix 'kizamu-check-' -StartupFailureMessage {
    param($item, $process, $logs)

    Get-Content (Join-Path $logs "$($item.Name).out"), (Join-Path $logs "$($item.Name).err") -ErrorAction SilentlyContinue | Write-Host
    "$($item.Name) を起動できませんでした。"
}
