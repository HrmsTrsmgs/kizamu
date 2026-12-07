#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

function Test-ReleaseBundleBuildIncludesReferenceAndReleaseManifest {
    ArrangeForTest-ReleaseBundleBuildIncludesReferenceAndReleaseManifest -Test {
        $commit = '0123456789abcdef0123456789abcdef01234567'
        $digests = $releaseBundleFixture.ImageDigests
        $expectedReferenceSha256 = (Get-FileHash -LiteralPath $releaseBundleFixture.ReferenceArchive -Algorithm SHA256).Hash.ToLowerInvariant()
        $expectedImages = @{
            aspnetApi = "kizamu-api@$($digests.aspnetApi)"
            nodeApi = "kizamu-node-api@$($digests.nodeApi)"
            blazor = "kizamu-web@$($digests.blazor)"
            react = "kizamu-react@$($digests.react)"
        }

        & (Join-Path $PSScriptRoot '../../scripts/Build-ReleaseBundle.ps1') -Commit $commit -ReferenceArchive $releaseBundleFixture.ReferenceArchive -ImageDigests $digests -Distribution 'FixtureLinux' | Out-Null

        if ($releaseBundleFixture.Builds.Count -ne 1) {
            throw 'リリースバンドルを1回ビルドする必要があります。'
        }
        $build = $releaseBundleFixture.Builds[0]
        if ($build.Tag -cne "kizamu-release:$commit") {
            throw 'リリースバンドルのイメージタグがコミットと一致しません。'
        }
        if ($build.ReferenceSha256 -cne $expectedReferenceSha256) {
            throw 'ビルドコンテキストの reference.zip が入力 ZIP と一致しません。'
        }
        $manifest = $build.Manifest
        if ($manifest.commit -cne $commit -or $manifest.referenceSha256 -cne $expectedReferenceSha256) {
            throw 'release.json のコミットまたは参照 ZIP の SHA-256 が一致しません。'
        }
        if ($manifest.images.Count -ne $expectedImages.Count) {
            throw 'release.json のイメージ数が一致しません。'
        }
        foreach ($image in $expectedImages.GetEnumerator()) {
            if ($manifest.images[$image.Key] -cne $image.Value) {
                throw "release.json のイメージ参照が一致しません。キー $($image.Key)"
            }
        }

        Write-Output '参照 ZIP とリリースマニフェストを含むリリースバンドルをコミットのタグでビルドします。'
    }
}

function ArrangeForTest-ReleaseBundleBuildIncludesReferenceAndReleaseManifest {
    param([scriptblock]$Test)

    $fixtureName = "kizamu-release-bundle-test-$([guid]::NewGuid().ToString('N'))"
    $fixture = [IO.Directory]::CreateDirectory([IO.Path]::Combine([IO.Path]::GetTempPath(), $fixtureName))
    try {
        $referenceDirectory = $fixture.CreateSubdirectory('reference').FullName
        [IO.File]::WriteAllText((Join-Path $referenceDirectory 'index.html'), '<p>Reference fixture</p>')
        $referenceArchive = Join-Path $fixture.FullName 'input.zip'
        [IO.Compression.ZipFile]::CreateFromDirectory($referenceDirectory, $referenceArchive)
        $releaseBundleFixture = @{
            ReferenceArchive = $referenceArchive
            ImageDigests = @{
                aspnetApi = 'sha256:' + ('1' * 64)
                nodeApi = 'sha256:' + ('2' * 64)
                blazor = 'sha256:' + ('3' * 64)
                react = 'sha256:' + ('4' * 64)
            }
            Builds = [Collections.Generic.List[hashtable]]::new()
        }
        Set-Alias -Name docker -Value Invoke-RecordingReleaseBundleBuild -Scope Local
        Set-Alias -Name wsl.exe -Value Invoke-RecordingReleaseBundleWsl -Scope Local
        Set-Alias -Name az -Value Invoke-UnexpectedReleaseBundleAz -Scope Local

        & $Test
    } finally {
        $tempDirectory = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath([IO.Path]::GetTempPath()))
        if ($fixture.Parent.FullName -cne $tempDirectory) {
            throw 'テスト用一時ディレクトリの範囲を確認できません。'
        }
        $fixture.Delete($true)
    }
}

function Invoke-RecordingReleaseBundleBuild {
    if ($args[0] -cne 'build') {
        throw 'リリースバンドルのビルド中に予期しない Docker 操作がありました。'
    }

    $tag = $null
    for ($index = 1; $index -lt ($args.Count - 1); $index++) {
        switch -CaseSensitive -Regex ($args[$index]) {
            '^(-t|--tag)$' { $tag = $args[++$index] }
            '^--tag=(.+)$' { $tag = $Matches[1] }
        }
    }
    $context = $args[-1]
    $manifestPath = Join-Path $context 'release.json'
    $utf8 = [Text.UTF8Encoding]::new($false, $true)
    $manifestJson = $utf8.GetString([IO.File]::ReadAllBytes($manifestPath)).TrimStart([char]0xFEFF)
    $releaseBundleFixture.Builds.Add(@{
        Tag = $tag
        ReferenceSha256 = (Get-FileHash -LiteralPath (Join-Path $context 'reference.zip') -Algorithm SHA256).Hash.ToLowerInvariant()
        Manifest = ConvertFrom-Json -InputObject $manifestJson -AsHashtable
    })
    $global:LASTEXITCODE = 0
}

function Invoke-RecordingReleaseBundleWsl {
    if (($args[0..1] -join ' ') -cne '-d FixtureLinux') {
        throw 'WSL ディストリビューションの指定が異なります。'
    }
    $commandIndex = if ($args[2] -ceq '--') { 3 } else { 2 }
    switch -CaseSensitive ($args[$commandIndex]) {
        'wslpath' {
            $global:LASTEXITCODE = 0
            return $args[-1]
        }
        'docker' {
            $dockerArguments = @($args[($commandIndex + 1)..($args.Count - 1)])
            Invoke-RecordingReleaseBundleBuild @dockerArguments
        }
        default { throw 'リリースバンドルのビルド中に予期しない WSL 操作がありました。' }
    }
}

function Invoke-UnexpectedReleaseBundleAz {
    throw 'リリースバンドルのビルド中に Azure CLI が呼ばれました。'
}

Test-ReleaseBundleBuildIncludesReferenceAndReleaseManifest
