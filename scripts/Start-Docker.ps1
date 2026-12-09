<#
.SYNOPSIS
Composeで定義されたローカルコンテナをバックグラウンドで起動します。
.PARAMETER Distribution
WindowsでDocker CLIを実行するWSLディストリビューション名。省略した場合はUbuntu。
.OUTPUTS
System.Object
Docker Composeの標準出力。
.NOTES
起動に失敗した場合は例外を通知します。
#>
param(
    [string]$Distribution = 'Ubuntu'
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Invoke-DockerCompose.ps1') -Distribution $Distribution -ComposeCommand @('up', '-d') -FailureMessage 'Dockerコンテナーの起動に失敗しました。'
