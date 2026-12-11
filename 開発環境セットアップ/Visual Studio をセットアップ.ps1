#Requires -Version 7.0

<#
.SYNOPSIS
Visual Studioの必要な版とワークロードを準備します。
.PARAMETER Plan
導入計画だけを出力し、実際の導入・変更を行いません。
.PARAMETER NoInstall
指定時は既存のVisual Studioを変更せず、必要な版とワークロードがあることを確認します。
.PARAMETER NoEditor
指定の有無にかかわらず、VS Codeを開きません。
.OUTPUTS
System.Object
導入計画または処理の進捗。
#>
[CmdletBinding()]
param(
    [switch]$Plan,
    [switch]$NoInstall,
    [switch]$NoEditor
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot '開発環境をセットアップ.ps1') -Profile VisualStudio @PSBoundParameters
