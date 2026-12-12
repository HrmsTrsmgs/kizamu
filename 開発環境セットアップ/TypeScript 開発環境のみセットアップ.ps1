#Requires -Version 7.0

<#
.SYNOPSIS
共通の開発環境とTypeScriptプロファイルを準備し、リポジトリを検証します。設定に応じてPowerShellのテストも実行します。
.PARAMETER Plan
実行する工程と導入項目だけを計画として出力し、導入・ビルド・検証・エディター起動を行いません。
.PARAMETER NoInstall
ツールや拡張機能の導入を省略します。依存関係の復元・ビルド・検証は計画に従って実行します。
.PARAMETER NoEditor
セットアップ終了後にVS Codeを起動しません。
.OUTPUTS
System.Object
計画またはセットアップの進捗・検証結果。
#>
[CmdletBinding()]
param(
    [switch]$Plan,
    [switch]$NoInstall,
    [switch]$NoEditor
)

$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot '開発環境をセットアップ.ps1') -Profile TypeScript @PSBoundParameters
