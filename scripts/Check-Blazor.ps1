<#
.SYNOPSIS
ASP.NET Core APIとBlazorの実装をビルドし、ブラウザーで手動確認を行います。
.OUTPUTS
System.Object
ビルドコマンドの標準出力。ヘルス確認失敗時の診断や手動確認の案内はホストへ表示します。
.NOTES
APIとフロントエンドが使用するポートは空いている必要があります。終了時には今回起動したプロセスの停止とログの削除を試みます。
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'FrontendCheck.ps1')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$api = New-ApiCheckServer -Root $root -Name 'api'
$directory = Join-Path $root 'src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Server'
$frontend = New-DotnetCheckServer -Directory $directory -Port 5214 -Name 'frontend'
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
