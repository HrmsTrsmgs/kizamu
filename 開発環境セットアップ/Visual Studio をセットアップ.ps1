#Requires -Version 7.0
[CmdletBinding()]
param(
    [switch]$Plan,
    [switch]$NoInstall,
    [switch]$NoEditor
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot '開発環境をセットアップ.ps1') -Profile VisualStudio @PSBoundParameters
