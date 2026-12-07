#Requires -Version 7.0

function Get-ReleaseBundleImageReference {
    param([Parameter(Mandatory)][ValidatePattern('\A[0-9a-fA-F]{40}\z')][string]$Commit)

    "kizamu-release:$Commit"
}

# リリース対象のイメージとDockerfileの対応。
function Get-ReleaseImageDefinitions {
    @(
        @{ Key = 'aspnetApi'; Repository = 'kizamu-api'; Dockerfile = 'src/backends/aspnetcore/Dockerfile'; RequiresGoogleClientId = $false },
        @{ Key = 'nodeApi'; Repository = 'kizamu-node-api'; Dockerfile = 'src/backends/node/Dockerfile'; RequiresGoogleClientId = $false },
        @{ Key = 'blazor'; Repository = 'kizamu-web'; Dockerfile = 'src/frontends/dotnet/blazor/Dockerfile'; RequiresGoogleClientId = $true },
        @{ Key = 'react'; Repository = 'kizamu-react'; Dockerfile = 'src/frontends/typescript/react/Dockerfile'; RequiresGoogleClientId = $true }
    )
}

# リリースイメージのDocker build引数を組み立てる。
function New-ReleaseImageBuildArguments {
    param(
        [hashtable]$Image,
        [string]$Target,
        [string]$DockerRoot,
        [string]$GoogleClientId
    )

    $arguments = @(
        'build',
        '--file', "$DockerRoot/$($Image.Dockerfile)",
        '--tag', $Target
    )
    if ($Image.RequiresGoogleClientId) {
        $arguments += @('--build-arg', "GOOGLE_CLIENT_ID=$GoogleClientId")
    }
    $arguments += $DockerRoot
    $arguments
}
