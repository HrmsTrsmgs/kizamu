<#
.SYNOPSIS
Composeで定義されたローカル配布用のDockerイメージをビルドします。
.PARAMETER Distribution
WindowsでDocker CLIを実行するWSLディストリビューション名。省略した場合はUbuntu。
.OUTPUTS
System.Object
Docker Composeの標準出力。
.NOTES
ビルドに失敗した場合は例外を通知します。
#>
param(
    [string]$Distribution = 'Ubuntu'
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Invoke-DockerCompose.ps1') -Distribution $Distribution -ComposeCommand @('build') -FailureMessage 'Dockerイメージのビルドに失敗しました。'
