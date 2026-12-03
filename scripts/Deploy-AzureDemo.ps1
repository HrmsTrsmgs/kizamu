#Requires -Version 7.0
param(
    [ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')][string]$ImageTag,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../infra/azure/demo.json'),
    [string]$Distribution = 'Ubuntu',
    [string]$GoogleClientId = $env:GOOGLE_CLIENT_ID,
    [switch]$UseExistingImages,
    [switch]$Preview
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'azure/Common.ps1')
$config = Read-AzureConfig $ConfigPath
$infra = Join-Path $PSScriptRoot '../infra/azure'
if (-not $Preview -and -not $ImageTag) { throw 'デプロイにはImageTagを指定してください。' }
if ($GoogleClientId -notmatch '^[A-Za-z0-9_.-]+\.apps\.googleusercontent\.com$') { throw '有効なGoogle OAuthクライアントIDを指定してください。' }

$imageDefinitions = Get-AzureImageDefinitions
if ($UseExistingImages) {
    if (-not $ImageTag) { throw '既存イメージの指定にはImageTagが必要です。' }
    foreach ($image in $imageDefinitions) {
        Invoke-Az acr repository show --name $config.registryName --image "$($image.Repository):$ImageTag" --output none
    }
}

Invoke-AzureTemplate -Config $config -Template (Join-Path $infra 'foundation.bicep') -Name 'kizamu-foundation' -Preview:$Preview

$images = @{}
if ($ImageTag) {
    $registry = Invoke-Az acr show --name $config.registryName --query loginServer -o tsv
    foreach ($image in $imageDefinitions) {
        $images[$image.Key] = "$registry/$($image.Repository):$ImageTag"
    }
} else {
    # プレビューでは現在のイメージを使い、構成だけの差を確認する。
    foreach ($image in $imageDefinitions) {
        $images[$image.Key] = Invoke-Az containerapp show --resource-group $config.resourceGroup --name $config.apps.($image.PreviewAppKey).name --query 'properties.template.containers[0].image' -o tsv
    }
}
if (-not $Preview -and -not $UseExistingImages) {
    & (Join-Path $PSScriptRoot 'Publish-AzureImages.ps1') -ConfigPath $ConfigPath -ImageTag $ImageTag -Distribution $Distribution -GoogleClientId $GoogleClientId
}
Invoke-AzureTemplate -Config $config -Template (Join-Path $infra 'apps.bicep') -Name 'kizamu-apps' -AdditionalParameters @{ images = $images; googleClientId = $GoogleClientId } -Preview:$Preview
if (-not $Preview) { & (Join-Path $PSScriptRoot 'Test-AzureDemo.ps1') -ConfigPath $ConfigPath }
