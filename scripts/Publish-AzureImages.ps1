#Requires -Version 7.0
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')][string]$ImageTag,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_.-]+\.apps\.googleusercontent\.com$')][string]$GoogleClientId,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../infra/azure/demo.json'),
    [string]$Distribution = 'Ubuntu'
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'azure/Common.ps1')
. (Join-Path $PSScriptRoot 'Docker.ps1')
$config = Read-AzureConfig $ConfigPath
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$dockerHost = New-DockerHost -Distribution $Distribution
$registry = Invoke-Az acr show --name $config.registryName --query loginServer -o tsv
$authDir = Join-Path ([IO.Path]::GetTempPath()) ('kizamu-acr-' + [guid]::NewGuid().ToString('N'))
$parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($authDir)) -ne $parent) { throw '認証用一時パスが不正です。' }
[void][IO.Directory]::CreateDirectory($authDir)

function Invoke-PublishDocker {
    Invoke-DockerCommand $dockerHost (@('--config', $dockerAuthDir) + $args)
    if ($LASTEXITCODE -ne 0) { throw "Dockerが失敗しました: $($args[0])" }
}

try {
    $dockerRoot = Resolve-DockerPath -DockerHost $dockerHost -Path $root -FailureMessage 'WSLのビルドパスを取得できませんでした。'
    $dockerAuthDir = Resolve-DockerPath -DockerHost $dockerHost -Path $authDir -FailureMessage 'WSLの認証パスを取得できませんでした。'
    $token = Invoke-Az acr login --name $config.registryName --expose-token --query accessToken -o tsv
    $token | Invoke-DockerCommand $dockerHost @(
        '--config', $dockerAuthDir, 'login', $registry,
        '--username', '00000000-0000-0000-0000-000000000000', '--password-stdin'
    )
    if ($LASTEXITCODE -ne 0) { throw 'レジストリへのサインインに失敗しました。' }
    $token = $null
    foreach ($image in (Get-AzureImageDefinitions)) {
        $target = "$registry/$($image.Repository):$ImageTag"
        $buildArguments = @('build', '--file', "$dockerRoot/$($image.Dockerfile)", '--tag', $target)
        if ($image.RequiresGoogleClientId) {
            $buildArguments += @('--build-arg', "GOOGLE_CLIENT_ID=$GoogleClientId")
        }
        Invoke-PublishDocker @buildArguments $dockerRoot
        Invoke-PublishDocker push $target
    }
} finally {
    $token = $null
    if (Test-Path -LiteralPath $authDir) { Remove-Item -LiteralPath $authDir -Recurse -Force }
}
