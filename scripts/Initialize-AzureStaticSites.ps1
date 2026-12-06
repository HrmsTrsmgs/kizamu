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

. (Join-Path $PSScriptRoot 'azure/Common.ps1')

$template = Join-Path $PSScriptRoot '../infra/azure/static-sites.bicep'
$parameters = @(
    "portalSiteName=$PortalSiteName"
    "portalLocation=$PortalLocation"
    "documentationSiteName=$DocumentationSiteName"
    "documentationLocation=$DocumentationLocation"
)

$operation = if ($Preview) { 'what-if' } else { 'create' }
$options = if ($Preview) { @('--no-pretty-print', '-o', 'json') } else { @('--mode', 'Incremental', '-o', 'json') }
$azArguments = @('deployment', 'group', $operation, '--resource-group', $ResourceGroup, '--template-file', $template, '--parameters') + $parameters + $options
Invoke-Az @azArguments
