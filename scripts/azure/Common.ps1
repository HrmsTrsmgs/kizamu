#Requires -Version 7.0

<#
.SYNOPSIS
Azure CLIを呼び出し、異常終了を例外として伝えます。
.OUTPUTS
System.Object
Azure CLIが返した標準出力。
.NOTES
未宣言の引数列をそのままCLIへ渡します。
#>
function Invoke-Az {
    $output = & az @args
    if ($LASTEXITCODE -ne 0) { throw "Azure CLIが失敗しました: az $($args[0]) $($args[1])" }
    $output
}

<#
.SYNOPSIS
GitHub CLIを呼び出し、異常終了を例外として伝えます。
.OUTPUTS
System.Object
GitHub CLIが返した標準出力。
.NOTES
未宣言の引数列をそのままCLIへ渡します。
#>
function Invoke-Gh {
    $output = & gh @args
    if ($LASTEXITCODE -ne 0) { throw "GitHub CLIが失敗しました: gh $($args[0])" }
    $output
}

<#
.SYNOPSIS
Azure配布用の構成を読み取り、必要な設定とアプリ名を検証します。
.PARAMETER Path
配布先の構成を記述したJSONファイルのパス。
.OUTPUTS
System.Management.Automation.PSCustomObject
検証済みの配布構成。
.NOTES
必須のトップレベル設定が空または未指定、もしくはアプリ名の件数が6件でないか重複する構成は例外とします。
#>
function Read-AzureConfig([string]$Path) {
    $config = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    foreach ($field in @('resourceGroup', 'location', 'registryName', 'registrySku', 'environmentName', 'logsName', 'pullIdentityName', 'deploymentIdentityName', 'githubRepository', 'githubEnvironment', 'apps')) {
        if (-not $config.$field) { throw "構成に $field がありません。" }
    }
    $names = @($config.apps.PSObject.Properties | ForEach-Object { $_.Value.name })
    if ($names.Count -ne 6 -or ($names | Select-Object -Unique).Count -ne 6) { throw '6サービスには異なる名前を指定してください。' }
    $config
}

<#
.SYNOPSIS
Azure向け配布イメージとビルド・配備・プレビューで使用する設定の対応表を返します。
.OUTPUTS
System.Collections.Hashtable
四種類のイメージについて、配布上のキー、リポジトリ名、Dockerfile、プレビュー対象、Googleログイン設定の要否を含む項目。
#>
function Get-AzureImageDefinitions {
    @(
        @{ Key = 'aspnetApi'; Repository = 'kizamu-api'; Dockerfile = 'src/backends/aspnetcore/Dockerfile'; PreviewAppKey = 'aspnetApi'; RequiresGoogleClientId = $false },
        @{ Key = 'nodeApi'; Repository = 'kizamu-node-api'; Dockerfile = 'src/backends/node/Dockerfile'; PreviewAppKey = 'nodeApi'; RequiresGoogleClientId = $false },
        @{ Key = 'blazor'; Repository = 'kizamu-web'; Dockerfile = 'src/frontends/dotnet/blazor/Dockerfile'; PreviewAppKey = 'blazorAspnet'; RequiresGoogleClientId = $true },
        @{ Key = 'react'; Repository = 'kizamu-react'; Dockerfile = 'src/frontends/typescript/react/Dockerfile'; PreviewAppKey = 'reactAspnet'; RequiresGoogleClientId = $true }
    )
}

<#
.SYNOPSIS
配布イメージのキーに対応するGHCR参照名を返します。
.PARAMETER Config
GitHubリポジトリを含む配布構成。
.PARAMETER ImageTag
各イメージに付けるタグ。
.OUTPUTS
System.Collections.Hashtable
配布イメージのキーをGHCR参照名に対応付けた表。
#>
function Get-AzureImageReferences($Config, [string]$ImageTag) {
    $owner = $Config.githubRepository.Split('/')[0].ToLowerInvariant()
    $references = @{}
    foreach ($image in (Get-AzureImageDefinitions)) {
        $references[$image.Key] = "ghcr.io/$owner/$($image.Repository):$ImageTag"
    }
    $references
}

<#
.SYNOPSIS
指定ディレクトリにGHCRの空のDocker認証設定を書き込みます。
.PARAMETER Directory
作成済みのDocker設定用ディレクトリ。
.NOTES
config.jsonを上書きします。ディレクトリの作成と削除は呼び出し元が管理します。
#>
function Write-EmptyGhcrDockerConfig([string]$Directory) {
    @{ auths = @{ 'ghcr.io' = @{} } } | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $Directory 'config.json')
}

<#
.SYNOPSIS
JSONを必要とする処理へ一時ファイルを渡し、処理後に片付けます。
.PARAMETER Data
JSONとして変換するデータ。
.PARAMETER Depth
JSONとして表現するオブジェクトの変換深度。
.PARAMETER Action
一時JSONのパスを第一引数として受け取る処理。
.OUTPUTS
System.Object
Actionが返した出力をそのまま返します。
.NOTES
UTF-8 BOMなしで書き込み、処理中はファイルを利用できます。成否にかかわらず一時ファイルが残っていれば削除します。後始末の失敗で例外が発生した場合、書き込み・処理の元の例外が保持されるとは限りません。
#>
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

<#
.SYNOPSIS
指定したAzureテンプレートと構成で配備またはプレビューを行います。
.PARAMETER Config
配布先リソースグループとテンプレートの共通構成。
.PARAMETER Template
対象のBicepテンプレートのパス。
.PARAMETER Name
実際のAzureデプロイで使用する名前。
.PARAMETER AdditionalParameters
テンプレートへ追加で渡すパラメーター名と値。
.PARAMETER Preview
指定時は実配備せずwhat-if結果だけを確認します。
.OUTPUTS
System.Object
プレビュー時は無視対象（Ignore）を除いた変更計画のJSON。実配備の成功時は通常出力を返しません。
.NOTES
実配備は増分モードで行います。配備またはプレビューに失敗した場合は例外を通知します。処理後は成否にかかわらず一時パラメーターファイルを片付けます。
#>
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
