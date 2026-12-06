#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

# 作品ポータルと仕様書を別々のFreeサイトとして指定できる。
$templateDirectory = Join-Path $PSScriptRoot '../../infra/azure'
$testName = "static-sites-test-$([guid]::NewGuid().ToString('N'))"
$parametersPath = Join-Path $templateDirectory "$testName.bicepparam"
$snapshotPath = Join-Path $templateDirectory "$testName.snapshot.json"
$bicep = Get-Command bicep -ErrorAction SilentlyContinue
if (-not $bicep) { $bicep = Join-Path $env:USERPROFILE '.azure/bin/bicep.exe' }

# 各Static Web AppのARMリソースにpropertiesオブジェクトを指定する。
$template = & $bicep build (Join-Path $templateDirectory 'static-sites.bicep') --stdout
if ($LASTEXITCODE -ne 0) { throw 'ARMテンプレートを生成できませんでした。' }
$resources = @((($template -join "`n") | ConvertFrom-Json).resources | Where-Object { $_.type -eq 'Microsoft.Web/staticSites' })
if ($resources.Count -ne 2) { throw 'propertiesの検証にはStatic Web Appsが2つ必要です。' }
foreach ($resource in $resources) {
    if ($resource.properties -isnot [pscustomobject]) { throw 'Static Web Appにpropertiesオブジェクトが必要です。' }
}
Write-Output '各Static Web Appにpropertiesオブジェクトが指定されています。'

try {
    @(
        "using './static-sites.bicep'"
        "param portalSiteName = 'example-portal'"
        "param portalLocation = 'eastus2'"
        "param documentationSiteName = 'example-documentation'"
        "param documentationLocation = 'westus2'"
    ) | Set-Content -LiteralPath $parametersPath -Encoding utf8

    & $bicep snapshot $parametersPath --mode overwrite --resource-group test-group --location centralus --subscription-id '00000000-0000-0000-0000-000000000000'
    if ($LASTEXITCODE -ne 0) { throw '静的サイトのスナップショットを生成できませんでした。' }
    $snapshot = Get-Content -LiteralPath $snapshotPath -Raw | ConvertFrom-Json
    $sites = @($snapshot.predictedResources | Where-Object { $_.type -eq 'Microsoft.Web/staticSites' })
    if ($sites.Count -ne 2) { throw '独立したStatic Web Appsが2つ必要です。' }

    foreach ($site in @(
        @{ Name = 'example-portal'; Location = 'eastus2' },
        @{ Name = 'example-documentation'; Location = 'westus2' }
    )) {
        $matching = @($sites | Where-Object {
            $_.name -eq $site.Name -and $_.location -eq $site.Location -and $_.sku.name -eq 'Free'
        })
        if ($matching.Count -ne 1) { throw "指定した名前とリージョンのFreeサイトがありません: $($site.Name)" }
    }
    Write-Output '作品ポータルと仕様書の名前とリージョンを指定でき、各サイトはFree SKUです。'
} finally {
    foreach ($path in @($parametersPath, $snapshotPath)) {
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
    }
}
