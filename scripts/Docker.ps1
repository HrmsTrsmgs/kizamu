# Docker CLIの起動先と、同じホストへパスを渡す方式を決める。
function New-DockerHost {
    param(
        [string]$Distribution,
        [bool]$IsWindowsHost = $IsWindows,
        [switch]$RunAsRoot
    )

    if (-not $IsWindowsHost) {
        return @{ Command = 'docker'; DockerPrefix = @(); PathPrefix = $null; UseForwardSlashes = $false }
    }
    if ($RunAsRoot) {
        return @{
            Command = 'wsl.exe'
            DockerPrefix = @('--distribution', $Distribution, '--user', 'root', '--exec', 'docker')
            PathPrefix = @('--distribution', $Distribution, '--exec', 'wslpath', '-a')
            UseForwardSlashes = $false
        }
    }
    @{
        Command = 'wsl.exe'
        DockerPrefix = @('-d', $Distribution, '--', 'docker')
        PathPrefix = @('-d', $Distribution, '--', 'wslpath', '-a')
        UseForwardSlashes = $true
    }
}

# ネイティブではそのまま使い、WSLでは呼び出し先のパスへ変換する。
function Resolve-DockerPath {
    param(
        [hashtable]$DockerHost,
        [string]$Path,
        [string]$FailureMessage,
        [switch]$RequirePath
    )

    if ($null -eq $DockerHost.PathPrefix) { return $Path }
    if ($DockerHost.UseForwardSlashes) { $Path = $Path.Replace('\', '/') }

    $arguments = @($DockerHost.PathPrefix) + $Path
    $resolvedPath = & $DockerHost.Command @arguments
    if ($LASTEXITCODE -ne 0 -or ($RequirePath -and -not $resolvedPath)) { throw $FailureMessage }
    $resolvedPath
}

# 渡されたDocker引数と標準入力・標準出力・終了コードを、選んだホストへそのまま通す。
function Invoke-DockerCommand([hashtable]$DockerHost, [object[]]$DockerArguments) {
    $arguments = @($DockerHost.DockerPrefix) + $DockerArguments
    if ($MyInvocation.ExpectingInput) {
        $input | & $DockerHost.Command @arguments
    } else {
        & $DockerHost.Command @arguments
    }
}
