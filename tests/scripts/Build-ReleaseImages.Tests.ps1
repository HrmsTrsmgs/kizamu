#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

function Invoke-RecordingDockerBuild {
    if ($args[0] -cne 'build') {
        throw 'ローカルイメージのビルド中に予期しないDocker操作がありました。'
    }

    $tag = $null
    $dockerfile = $null
    $googleArguments = @(
        for ($index = 1; $index -lt $args.Count; $index++) {
            switch -CaseSensitive -Regex ($args[$index]) {
                '^(-t|--tag)$' { $tag = $args[++$index] }
                '^(-f|--file)$' { $dockerfile = $args[++$index] }
                '^--build-arg$' {
                    $argument = $args[++$index]
                    if ($argument -clike 'GOOGLE_CLIENT_ID=*') { $argument }
                }
            }
        }
    )
    $recipe = ([string]$dockerfile).Replace('\', '/')
    $recipe = $recipe.Replace("$($releaseBuildFixture.DockerRoot)/", '')
    $releaseBuildFixture.Builds.Add("$tag $recipe $($googleArguments -join ' ')".TrimEnd())
    $global:LASTEXITCODE = 0
}

function Invoke-RecordingWslBuild {
    if (($args[0..1] -join ' ') -cne '-d FixtureLinux') {
        throw 'WSLディストリビューションの指定が異なります。'
    }
    $commandIndex = if ($args[2] -ceq '--') { 3 } else { 2 }
    if ($args[$commandIndex] -ceq 'wslpath') {
        $global:LASTEXITCODE = 0
        return $releaseBuildFixture.DockerRoot
    }
    if ($args[$commandIndex] -cne 'docker') {
        throw 'ローカルイメージのビルド中に予期しないWSL操作がありました。'
    }
    $dockerArguments = @($args[($commandIndex + 1)..($args.Count - 1)])
    Invoke-RecordingDockerBuild @dockerArguments
}

function Invoke-UnexpectedAz {
    throw 'ローカルイメージのビルド中にAzure CLIが呼ばれました。'
}

function Arrange-ReleaseImageBuild {
    $dockerRoot = if ($IsWindows) { '/fixture/repository' } else {
        (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
    }
    $script:releaseBuildFixture = @{
        DockerRoot = $dockerRoot
        Builds = [Collections.Generic.List[string]]::new()
    }
    Set-Alias -Name docker -Value Invoke-RecordingDockerBuild -Scope Script -Force
    Set-Alias -Name wsl.exe -Value Invoke-RecordingWslBuild -Scope Script -Force
    Set-Alias -Name az -Value Invoke-UnexpectedAz -Scope Script -Force
}

Arrange-ReleaseImageBuild

& (Join-Path $PSScriptRoot '../../scripts/Build-ReleaseImages.ps1') -ImageTag 'test-release' -GoogleClientId 'fixture.apps.googleusercontent.com' -Distribution 'FixtureLinux' | Out-Null

$expectedBuilds = @(
    'kizamu-api:test-release src/backends/aspnetcore/Dockerfile'
    'kizamu-node-api:test-release src/backends/node/Dockerfile'
    'kizamu-web:test-release src/frontends/dotnet/blazor/Dockerfile GOOGLE_CLIENT_ID=fixture.apps.googleusercontent.com'
    'kizamu-react:test-release src/frontends/typescript/react/Dockerfile GOOGLE_CLIENT_ID=fixture.apps.googleusercontent.com'
)
if ((($releaseBuildFixture.Builds | Sort-Object) -join "`n") -cne (($expectedBuilds | Sort-Object) -join "`n")) {
    throw '指定タグでビルドしたイメージ、DockerfileまたはGoogleクライアントIDの組み合わせが異なります。'
}
Write-Output '指定タグで4種類のイメージをローカルにビルドし、画面用の2種類にGoogleクライアントIDを渡します。'
