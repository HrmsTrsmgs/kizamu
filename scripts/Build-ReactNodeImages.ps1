param(
    [string]$Distribution = 'Ubuntu'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
. (Join-Path $PSScriptRoot 'Docker.ps1')
$dockerHost = New-DockerHost -Distribution $Distribution
$dockerRoot = Resolve-DockerPath -DockerHost $dockerHost -Path $root -FailureMessage 'WSL内のパスを取得できませんでした。' -RequirePath

Invoke-DockerCommand $dockerHost @('build', '-f', "$dockerRoot/src/backends/node/Dockerfile", '-t', 'kizamu-node-api:local', $dockerRoot)
if ($LASTEXITCODE -ne 0) { throw 'Node APIイメージのビルドに失敗しました。' }

Invoke-DockerCommand $dockerHost @('build', '-f', "$dockerRoot/src/frontends/typescript/react/Dockerfile", '-t', 'kizamu-react:local', $dockerRoot)
if ($LASTEXITCODE -ne 0) { throw 'Reactイメージのビルドに失敗しました。' }

Write-Host 'kizamu-node-api:local と kizamu-react:local をビルドしました。'
