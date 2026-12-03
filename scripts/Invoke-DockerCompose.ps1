param(
    [string]$Distribution,
    [string[]]$ComposeCommand,
    [string]$FailureMessage
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Docker.ps1')
$dockerHost = New-DockerHost -Distribution $Distribution -RunAsRoot
$composeFile = Resolve-DockerPath -DockerHost $dockerHost -Path (Join-Path $PSScriptRoot '../compose.yaml') -FailureMessage 'Composeファイルのパスを変換できませんでした。'
Invoke-DockerCommand $dockerHost (@('compose', '-f', $composeFile) + $ComposeCommand)
if ($LASTEXITCODE -ne 0) { throw $FailureMessage }
