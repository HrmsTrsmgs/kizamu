#Requires -Version 7.0
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')][string]$ImageTag,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_.-]+\.apps\.googleusercontent\.com$')][string]$GoogleClientId,
    [string]$Distribution = 'Ubuntu'
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReleaseImages.ps1')
. (Join-Path $PSScriptRoot 'Docker.ps1')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$dockerHost = New-DockerHost -Distribution $Distribution
$buildContextRoot = Resolve-DockerPath -DockerHost $dockerHost -Path $root -FailureMessage 'WSLのビルドパスを取得できませんでした。' -RequirePath
foreach ($image in (Get-ReleaseImageDefinitions)) {
    $target = "$($image.Repository):$ImageTag"
    $buildArguments = New-ReleaseImageBuildArguments -Image $image -Target $target -DockerRoot $buildContextRoot -GoogleClientId $GoogleClientId
    Invoke-DockerCommand $dockerHost $buildArguments
    if ($LASTEXITCODE -ne 0) { throw 'Dockerが失敗しました: build' }
}
