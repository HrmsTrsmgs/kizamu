#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

<#
.SYNOPSIS
Bicep CLIを探索し、Azure構成のコンパイル結果を返します。
.OUTPUTS
コンパイルされたAzure Resource Managerテンプレート。
.NOTES
Bicep CLIが必要です。見つからない場合またはコンパイルに失敗した場合は例外を送出します。
#>
function Get-CompiledAzureTemplate {
    $bicep = Get-Command bicep -ErrorAction SilentlyContinue
    if (-not $bicep) {
        $bicep = Join-Path $HOME '.azure/bin/bicep.exe'
        if (-not (Test-Path -LiteralPath $bicep)) { throw 'Bicep CLIが見つかりません。' }
    } else {
        $bicep = $bicep.Source
    }

    $templatePath = Join-Path $PSScriptRoot '../../infra/azure/apps.bicep'
    $json = & $bicep build $templatePath --stdout --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Bicepのコンパイルに失敗しました。' }
    $json | ConvertFrom-Json
}

<#
.SYNOPSIS
コンパイルされたAzure構成に、ヘルスチェックを大文字小文字も区別して完全一致で受ける経路があることを検証します。
.OUTPUTS
経路が存在する場合、確認メッセージを出力します。
.NOTES
Bicep CLIが必要です。対象経路がない場合は例外を送出します。配備やHTTP通信は行わず、経路の転送先や他の経路の公開範囲は検証しません。
#>
function Test-AzureHealthExactRoute {
    $template = Get-CompiledAzureTemplate
    $routeConfigs = @($template.resources | Where-Object { $_.type -eq 'Microsoft.App/managedEnvironments/httpRouteConfigs' })
    $healthRoutes = @($routeConfigs | ForEach-Object { $_.properties.rules } | ForEach-Object { $_.routes } | Where-Object { $_.match.path -ceq '/api/health' -and $_.match.caseSensitive -ne $false })
    if ($healthRoutes.Count -eq 0) { throw '/api/health に完全一致する公開経路がありません。' }
    Write-Output 'ヘルスチェックに完全一致する経路があります。'
}

Test-AzureHealthExactRoute
