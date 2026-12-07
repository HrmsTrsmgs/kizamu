#Requires -Version 7.0

param(
    [Parameter(Mandatory = $true)]
    [string] $ReferenceDirectory,
    [Parameter(Mandatory = $true)]
    [string] $OutputPath
)

$ErrorActionPreference = 'Stop'

$referencePath = (Resolve-Path -LiteralPath $ReferenceDirectory).Path
$archivePath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
$archiveDirectory = [IO.Path]::GetDirectoryName($archivePath)
[IO.Directory]::CreateDirectory($archiveDirectory) | Out-Null

$tempArchivePath = Join-Path $archiveDirectory "$([IO.Path]::GetFileName($archivePath)).$([guid]::NewGuid().ToString('N')).tmp"
try {
    $archive = [IO.Compression.ZipFile]::Open($tempArchivePath, [IO.Compression.ZipArchiveMode]::Create)
    try {
        Get-ChildItem -LiteralPath $referencePath -File -Recurse | Where-Object Extension -NE '.map' | ForEach-Object {
            $entryPath = [IO.Path]::GetRelativePath($referencePath, $_.FullName).Replace([IO.Path]::DirectorySeparatorChar, '/')
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entryPath) | Out-Null
        }
    } finally {
        $archive.Dispose()
    }

    [IO.File]::Move($tempArchivePath, $archivePath, $true)
} finally {
    if ([IO.File]::Exists($tempArchivePath)) {
        [IO.File]::Delete($tempArchivePath)
    }
}