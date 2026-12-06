#Requires -Version 7.0
param(
    [Parameter(Mandatory)]
    [string]$ResourceGroup,
    [Parameter(Mandatory)]
    [string]$PortalSiteName,
    [Parameter(Mandatory)]
    [string]$PortalLocation,
    [Parameter(Mandatory)]
    [string]$DocumentationSiteName,
    [Parameter(Mandatory)]
    [string]$DocumentationLocation,
    [switch]$Preview
)

$ErrorActionPreference = 'Stop'
if (-not $Preview) { throw '静的サイトの初期化は現在プレビューのみ対応しています。-Preview を指定してください。' }

. (Join-Path $PSScriptRoot 'azure/Common.ps1')

$template = Join-Path $PSScriptRoot '../infra/azure/static-sites.bicep'
$parameters = @(
    "portalSiteName=$PortalSiteName"
    "portalLocation=$PortalLocation"
    "documentationSiteName=$DocumentationSiteName"
    "documentationLocation=$DocumentationLocation"
)

$azArguments = @('deployment', 'group', 'what-if', '--resource-group', $ResourceGroup, '--template-file', $template, '--parameters') + $parameters + @('--no-pretty-print', '-o', 'json')
Invoke-Az @azArguments
