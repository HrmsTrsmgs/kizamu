#Requires -Version 7.0

function Invoke-Az {
    $output = & az @args
    if ($LASTEXITCODE -ne 0) { throw "Azure CLIが失敗しました: az $($args[0]) $($args[1])" }
    $output
}

function Invoke-Gh {
    $output = & gh @args
    if ($LASTEXITCODE -ne 0) { throw "GitHub CLIが失敗しました: gh $($args[0])" }
    $output
}

function Read-AzureConfig([string]$Path) {
    $config = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    foreach ($field in @('resourceGroup', 'location', 'registryName', 'registrySku', 'environmentName', 'logsName', 'pullIdentityName', 'deploymentIdentityName', 'githubRepository', 'githubEnvironment', 'apps')) {
        if (-not $config.$field) { throw "構成に $field がありません。" }
    }
    $names = @($config.apps.PSObject.Properties | ForEach-Object { $_.Value.name })
    if ($names.Count -ne 6 -or ($names | Select-Object -Unique).Count -ne 6) { throw '6サービスには異なる名前を指定してください。' }
    $config
}

# Azureの配布イメージと、ビルド・配備・プレビューで使う設定の対応。
function Get-AzureImageDefinitions {
    @(
        @{ Key = 'aspnetApi'; Repository = 'kizamu-api'; Dockerfile = 'src/backends/aspnetcore/Dockerfile'; PreviewAppKey = 'aspnetApi'; RequiresGoogleClientId = $false },
        @{ Key = 'nodeApi'; Repository = 'kizamu-node-api'; Dockerfile = 'src/backends/node/Dockerfile'; PreviewAppKey = 'nodeApi'; RequiresGoogleClientId = $false },
        @{ Key = 'blazor'; Repository = 'kizamu-web'; Dockerfile = 'src/frontends/dotnet/blazor/Dockerfile'; PreviewAppKey = 'blazorAspnet'; RequiresGoogleClientId = $true },
        @{ Key = 'react'; Repository = 'kizamu-react'; Dockerfile = 'src/frontends/typescript/react/Dockerfile'; PreviewAppKey = 'reactAspnet'; RequiresGoogleClientId = $true }
    )
}

# JSONを必要とするCLIへの受け渡しが終わるまで一時ファイルを保持する。
function Invoke-WithTemporaryJson {
    param(
        $Data,
        [int]$Depth,
        [scriptblock]$Action
    )
    $file = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName() + '.json')
    try {
        $Data | ConvertTo-Json -Depth $Depth | Set-Content -LiteralPath $file -Encoding utf8
        & $Action $file
    } finally {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
    }
}

function Invoke-AzureTemplate {
    param(
        $Config,
        [string]$Template,
        [string]$Name,
        [hashtable]$AdditionalParameters = @{},
        [switch]$Preview
    )
    $parameters = @{ config = @{ value = $Config } }
    foreach ($key in $AdditionalParameters.Keys) { $parameters[$key] = @{ value = $AdditionalParameters[$key] } }
    Invoke-WithTemporaryJson -Data @{ parameters = $parameters } -Depth 20 -Action {
        param([string]$JsonPath)
        if ($Preview) {
            Invoke-Az deployment group what-if --resource-group $Config.resourceGroup --template-file $Template --parameters "@$JsonPath" --no-pretty-print --query "changes[?changeType!='Ignore'].{resource:resourceId,change:changeType,properties:delta[].path}" -o json
        } else {
            Invoke-Az deployment group create --resource-group $Config.resourceGroup --name $Name --template-file $Template --parameters "@$JsonPath" --mode Incremental --output none
        }
    }
}
