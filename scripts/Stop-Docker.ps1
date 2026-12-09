<#
.SYNOPSIS
Composeで起動したローカル環境を停止し、対象コンテナとネットワークを削除します。
.PARAMETER Distribution
WindowsでDocker CLIを実行するWSLディストリビューション名。省略した場合はUbuntu。
.OUTPUTS
System.Object
Docker Composeの標準出力。
.NOTES
停止・削除に失敗した場合は例外を通知します。
#>
param(
    [string]$Distribution = 'Ubuntu'
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Invoke-DockerCompose.ps1') -Distribution $Distribution -ComposeCommand @('down') -FailureMessage 'Dockerコンテナーの停止に失敗しました。'
