<#
.SYNOPSIS
Docker CLIの起動先と、同じホストへパスを渡す方式を決めます。
.PARAMETER Distribution
WindowsでDockerを実行するWSLディストリビューション名。ネイティブ実行では使用しません。
.PARAMETER IsWindowsHost
Windows上の実行としてWSLを使用する場合はtrue。省略時は現在のOSで判定します。
.PARAMETER RunAsRoot
Windowsでは指定されたWSLのrootユーザーでDockerを実行する設定を使用します。ネイティブ実行では影響しません。
.OUTPUTS
System.Collections.Hashtable
コマンド、Docker引数の接頭辞、パス変換の接頭辞、スラッシュ変換の指定をまとめた実行設定。
#>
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

<#
.SYNOPSIS
Dockerが動くホストから参照できるパスへ変換します。
.PARAMETER DockerHost
New-DockerHostが返したDockerホストの実行設定。
.PARAMETER Path
パス変換を行う前の呼び出し元のパス。
.PARAMETER FailureMessage
パスをDockerの実行先で参照できる形式に変換できない場合に通知する例外メッセージ。
.PARAMETER RequirePath
指定時は変換結果が空の場合も失敗として扱います。
.OUTPUTS
System.String
ネイティブ実行では元のパス、WSL実行ではDockerの実行先で参照できるパス。RequirePathを指定しない場合は変換結果が空のこともあります。
#>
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

<#
.SYNOPSIS
選んだホストへDocker CLIの引数と標準入力を渡します。
.PARAMETER DockerHost
New-DockerHostが返したDockerホストの実行設定。
.PARAMETER DockerArguments
Docker CLIへ順番どおりに渡す引数。
.OUTPUTS
System.Object
Docker CLIの標準出力。
.NOTES
パイプライン入力がある場合はそのままCLIへ渡し、終了コードは呼び出し元で判定できるように保ちます。
#>
function Invoke-DockerCommand([hashtable]$DockerHost, [object[]]$DockerArguments) {
    $arguments = @($DockerHost.DockerPrefix) + $DockerArguments
    if ($MyInvocation.ExpectingInput) {
        $input | & $DockerHost.Command @arguments
    } else {
        & $DockerHost.Command @arguments
    }
}
