#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

function Test-ReferenceArchivePreservesPathsAndOmitsSourceMaps {
    $expectedPaths = @(
        'index.html'
        'dotnet/index.html'
        'openapi/index.html'
        'openapi/swagger-ui-bundle.js'
        'openapi/swagger-ui.css'
        'openapi/LICENSE'
        'openapi/NOTICE'
        'typescript/index.html'
        'typescript/assets/main.js'
    )
    $sourceMaps = @(
        'index.js.map'
        'openapi/swagger-ui-bundle.js.map'
        'typescript/assets/main.js.map'
    )

    ArrangeForTest-ReferenceArchivePreservesPathsAndOmitsSourceMaps -Files ($expectedPaths + $sourceMaps) -Test {
        param([string]$ReferenceDirectory, [string]$OutputPath)

        & (Join-Path $PSScriptRoot '../../scripts/Pack-Reference.ps1') -ReferenceDirectory $ReferenceDirectory -OutputPath $OutputPath

        $actualPaths = @(Get-ArchiveFilePaths -Path $OutputPath)
        if (Compare-Object -ReferenceObject $expectedPaths -DifferenceObject $actualPaths -CaseSensitive) {
            throw "ZIP 内のファイルが一致しません。期待値: $($expectedPaths -join ', ')。実際: $($actualPaths -join ', ')。"
        }
        Write-Output '静的資料の公開用ファイルを元の相対位置に収録し、ソースマップを除外します。'
    }
}

function ArrangeForTest-ReferenceArchivePreservesPathsAndOmitsSourceMaps {
    param([string[]]$Files, [scriptblock]$Test)

    $fixtureName = "kizamu-reference-archive-test-$([guid]::NewGuid().ToString('N'))"
    $fixture = [IO.Directory]::CreateDirectory([IO.Path]::Combine([IO.Path]::GetTempPath(), $fixtureName))
    try {
        $referenceDirectory = $fixture.CreateSubdirectory('reference').FullName
        foreach ($file in $files) {
            $path = Join-Path $referenceDirectory $file
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
            [IO.File]::WriteAllText($path, 'fixture')
        }

        & $Test $referenceDirectory (Join-Path $fixture.FullName 'reference.zip')
    } finally {
        $tempDirectory = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath([IO.Path]::GetTempPath()))
        if ($fixture.Parent.FullName -cne $tempDirectory) {
            throw 'テスト用一時ディレクトリの範囲を確認できません。'
        }
        $fixture.Delete($true)
    }
}

function Get-ArchiveFilePaths {
    param([string]$Path)

    $archive = [IO.Compression.ZipFile]::OpenRead($Path)
    try {
        $archive.Entries | Where-Object Name | ForEach-Object FullName
    } finally {
        $archive.Dispose()
    }
}

Test-ReferenceArchivePreservesPathsAndOmitsSourceMaps
