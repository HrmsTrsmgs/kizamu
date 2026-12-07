#Requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$Commit,
    [Parameter(Mandatory)][ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })][string]$ReferenceArchive,
    [Parameter(Mandatory)][hashtable]$ImageDigests,
    [string]$Distribution = 'Ubuntu'
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'ReleaseImages.ps1')
. (Join-Path $PSScriptRoot 'Docker.ps1')

$localBundleImage = Get-ReleaseBundleImageReference -Commit $Commit
$images = Get-ReleaseImageDefinitions
$manifestImages = @{}
foreach ($image in $images) {
    $key = $image.Key
    if (-not $ImageDigests.ContainsKey($key)) { throw "イメージダイジェストがありません: $key" }
    if ($ImageDigests[$key] -isnot [string] -or $ImageDigests[$key] -cnotmatch '\Asha256:[0-9a-f]{64}\z') { throw "イメージダイジェストが不正です: $key" }
    $manifestImages[$key] = "$($image.Repository)@$($ImageDigests[$key])"
}
if ($ImageDigests.Count -ne $images.Count) { throw 'イメージダイジェストのキーが不正です。' }

$dockerHost = New-DockerHost -Distribution $Distribution
$temporaryRoot = [IO.Path]::GetTempPath()
$buildDirectory = [IO.Directory]::CreateDirectory([IO.Path]::Combine($temporaryRoot, "kizamu-release-$([guid]::NewGuid().ToString('N'))"))
try {
    $referencePath = Join-Path $buildDirectory.FullName 'reference.zip'
    [IO.File]::Copy((Resolve-Path -LiteralPath $ReferenceArchive).Path, $referencePath)
    $referenceSha256 = (Get-FileHash -LiteralPath $referencePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $manifest = [ordered]@{ commit = $Commit; referenceSha256 = $referenceSha256; images = $manifestImages }
    $utf8 = [Text.UTF8Encoding]::new($false)
    [IO.File]::WriteAllText((Join-Path $buildDirectory.FullName 'release.json'), ($manifest | ConvertTo-Json -Depth 5 -Compress), $utf8)
    [IO.File]::WriteAllText((Join-Path $buildDirectory.FullName 'Dockerfile'), "FROM scratch`nCOPY reference.zip /reference.zip`nCOPY release.json /release.json`n", $utf8)
    $contextPath = Resolve-DockerPath -DockerHost $dockerHost -Path $buildDirectory.FullName -FailureMessage 'Dockerのビルドパスを取得できませんでした。' -RequirePath
    Invoke-DockerCommand $dockerHost @('build', '--file', "$contextPath/Dockerfile", '--tag', $localBundleImage, $contextPath)
    if ($LASTEXITCODE -ne 0) { throw 'Dockerが失敗しました: build' }
} finally {
    $tempDirectory = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($temporaryRoot))
    if ([IO.Path]::GetDirectoryName($buildDirectory.FullName) -cne $tempDirectory) { throw '一時ディレクトリの範囲を確認できません。' }
    $buildDirectory.Delete($true)
}
