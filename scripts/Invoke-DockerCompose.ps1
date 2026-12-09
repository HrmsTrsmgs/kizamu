<#
.SYNOPSIS
Composeの操作を選択されたDockerホストで実行します。
.PARAMETER Distribution
WindowsでComposeを実行するWSLディストリビューション名。
.PARAMETER ComposeCommand
Composeファイルを指定した後に渡すコマンドと引数列。
.PARAMETER FailureMessage
Docker Composeが異常終了した場合に通知するメッセージ。
.OUTPUTS
System.Object
Docker Composeの標準出力。
.NOTES
Composeファイルのパス変換やCLI操作に失敗した場合は例外を通知します。
#>
param(
    [string]$Distribution,
    [string[]]$ComposeCommand,
    [string]$FailureMessage
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Docker.ps1')
$dockerHost = New-DockerHost -Distribution $Distribution -RunAsRoot
$composeFile = Resolve-DockerPath -DockerHost $dockerHost -Path (Join-Path $PSScriptRoot '../compose.yaml') -FailureMessage 'Composeファイルのパスを変換できませんでした。'
Invoke-DockerCommand $dockerHost (@('compose', '-f', $composeFile) + $ComposeCommand)
if ($LASTEXITCODE -ne 0) { throw $FailureMessage }
