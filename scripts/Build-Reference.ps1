param(
    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$outputPath = [IO.Path]::GetFullPath($OutputDirectory)
$generatedDirectory = Join-Path $repositoryRoot '.artifacts/reference/dotnet'

& dotnet docfx (Join-Path $repositoryRoot 'docs/reference/docfx.json') --disableGitFeatures *> $null
if ($LASTEXITCODE -ne 0) {
    throw "DocFX の生成に失敗しました (exit code: $LASTEXITCODE)。"
}

$generatedPath = [IO.Path]::GetFullPath($generatedDirectory).TrimEnd([IO.Path]::DirectorySeparatorChar)
$outputDotnetDirectory = [IO.Path]::GetFullPath((Join-Path $outputPath 'dotnet')).TrimEnd([IO.Path]::DirectorySeparatorChar)
$pathComparison = if ($IsWindows) { [StringComparison]::OrdinalIgnoreCase } else { [StringComparison]::Ordinal }
$sameOutputDirectory = [string]::Equals($generatedPath, $outputDotnetDirectory, $pathComparison)

if (-not $sameOutputDirectory) {
    New-Item -ItemType Directory -Path $outputDotnetDirectory -Force | Out-Null
    Get-ChildItem -LiteralPath $generatedDirectory -Force | Copy-Item -Destination $outputDotnetDirectory -Recurse -Force
}

$manifestPath = Join-Path $outputDotnetDirectory 'manifest.json'
if (Test-Path -LiteralPath $manifestPath) {
    Remove-Item -LiteralPath $manifestPath -Force
}

& (Join-Path $PSScriptRoot 'Build-OpenApiReference.ps1') -OutputDirectory (Join-Path $outputPath 'openapi')
