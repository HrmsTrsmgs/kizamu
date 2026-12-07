#Requires -Version 7.0
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')][string]$ImageTag,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_.-]+\.apps\.googleusercontent\.com$')][string]$GoogleClientId,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../infra/azure/demo.json'),
    [string]$Distribution = 'Ubuntu',
    [string]$ReferenceArchive
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'azure/Common.ps1')
. (Join-Path $PSScriptRoot 'Docker.ps1')
$config = Read-AzureConfig $ConfigPath
$includeReleaseBundle = $PSBoundParameters.ContainsKey('ReferenceArchive')
if ($includeReleaseBundle) {
    $localBundleImage = Get-ReleaseBundleImageReference -Commit $ImageTag
    if (-not (Test-Path -LiteralPath $ReferenceArchive -PathType Leaf)) { throw '参照アーカイブがありません。' }
}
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
    $images = Get-ReleaseImageDefinitions
    $applicationTag = if ($includeReleaseBundle) { "release-$ImageTag" } else { $ImageTag }
    foreach ($image in $images) {
        $target = "$registry/$($image.Repository):$applicationTag"
        $buildArguments = New-ReleaseImageBuildArguments -Image $image -Target $target -DockerRoot $dockerRoot -GoogleClientId $GoogleClientId
        Invoke-PublishDocker @buildArguments
        Invoke-PublishDocker push $target
    }
    if ($includeReleaseBundle) {
        $imageDigests = @{}
        foreach ($image in $images) {
            $digest = Invoke-Az acr repository show --name $config.registryName --image "$($image.Repository):$applicationTag" --query digest -o tsv
            $imageDigests[$image.Key] = [string]$digest
        }
        & (Join-Path $PSScriptRoot 'Build-ReleaseBundle.ps1') -Commit $ImageTag -ReferenceArchive $ReferenceArchive -ImageDigests $imageDigests -Distribution $Distribution
        $registryBundleImage = "$registry/$localBundleImage"
        Invoke-PublishDocker tag $localBundleImage $registryBundleImage
        Invoke-PublishDocker push $registryBundleImage
    }
} finally {
    $token = $null
    if (Test-Path -LiteralPath $authDir) { Remove-Item -LiteralPath $authDir -Recurse -Force }
}
