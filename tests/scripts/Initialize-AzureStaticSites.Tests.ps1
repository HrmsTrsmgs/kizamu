#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$scriptPath = Join-Path $PSScriptRoot '../../scripts/Initialize-AzureStaticSites.ps1'
$templatePath = Join-Path $PSScriptRoot '../../infra/azure/static-sites.bicep'
$calls = [Collections.Generic.List[object]]::new()
$parameterFiles = @{}

# 実際のAzure CLIを呼ばず、参照とwhat-ifだけを受け付ける。
function Invoke-FakeAz {
    $call = @($args)
    $command = $call
    $optionIndex = -1
    for ($i = 0; $i -lt $command.Count; $i++) {
        if (([string]$command[$i]).StartsWith('-')) { $optionIndex = $i; break }
    }
    if ($optionIndex -ge 0) { $command = @($command | Select-Object -First $optionIndex) }
    $isWhatIf = $command.Count -eq 3 -and ($command -join ' ') -ceq 'deployment group what-if'
    $isReadOnly = $command.Count -ge 2 -and $command[-1] -cin @('show', 'list', 'exists', 'check-name')
    if (-not $isWhatIf -and -not $isReadOnly) { throw 'プレビューで許可されないAzure CLI操作です。' }
    foreach ($argument in $call) {
        if (([string]$argument).StartsWith('@')) {
            $parameterFiles[[string]$argument] = Get-Content -LiteralPath ([string]$argument).Substring(1) -Raw | ConvertFrom-Json -AsHashtable
        }
    }
    $calls.Add($call)
    $global:LASTEXITCODE = 0
    if ($call.Count -ge 3 -and ($call[0..2] -join ' ') -ceq 'deployment group what-if') { 'preview-result' }
}
Set-Alias -Name az -Value Invoke-FakeAz -Scope Local -Force

function Get-OptionValue([object[]]$Call, [string]$Option) {
    $index = [Array]::IndexOf($Call, $Option)
    if ($index -lt 0 -or $index + 1 -ge $Call.Count) { throw "オプション $Option が指定されていません。" }
    return $Call[$index + 1]
}

function Get-BicepParameters([object[]]$Call) {
    $parameters = @{}
    $readingParameters = $false
    foreach ($item in $Call) {
        $argument = [string]$item
        if ($argument -ceq '--parameters') { $readingParameters = $true; continue }
        if ($argument.StartsWith('--')) { $readingParameters = $false; continue }
        if (-not $readingParameters) { continue }
        if ($argument.StartsWith('@')) {
            foreach ($entry in $parameterFiles[$argument].parameters.GetEnumerator()) { $parameters[$entry.Key] = $entry.Value.value }
        } else {
            $pair = $argument.Split('=', 2)
            if ($pair.Count -ne 2) { throw 'Bicepパラメーターの形式が異なります。' }
            $parameters[$pair[0]] = $pair[1]
        }
    }
    return $parameters
}

$output = @(& $scriptPath -ResourceGroup 'test-group' -PortalSiteName 'test-portal' -PortalLocation 'eastus2' -DocumentationSiteName 'test-docs' -DocumentationLocation 'westus2' -Preview 6>&1)
$whatIfCalls = @($calls | Where-Object { $_.Count -ge 3 -and ($_[0..2] -join ' ') -ceq 'deployment group what-if' })
if ($whatIfCalls.Count -eq 0) { throw 'リソースグループのwhat-ifが実行されていません。' }
$call = $whatIfCalls[-1]
if ((Get-OptionValue $call '--resource-group') -cne 'test-group') { throw 'リソースグループが異なります。' }
if ([IO.Path]::GetFullPath((Get-OptionValue $call '--template-file')) -cne [IO.Path]::GetFullPath($templatePath)) { throw '静的サイト用Bicepが指定されていません。' }
$expectedParameters = @{
    portalSiteName = 'test-portal'
    portalLocation = 'eastus2'
    documentationSiteName = 'test-docs'
    documentationLocation = 'westus2'
}
$actualParameters = Get-BicepParameters $call
foreach ($entry in $expectedParameters.GetEnumerator()) {
    if ($actualParameters[$entry.Key] -cne $entry.Value) { throw "Bicepパラメーター $($entry.Key) が異なります。" }
}
if ($output -notcontains 'preview-result') { throw 'what-ifの結果が表示されません。' }
Write-Output '静的サイトのプレビューは指定した構成のwhat-if結果を表示します。'
