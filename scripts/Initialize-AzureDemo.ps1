#Requires -Version 7.0

<#
.SYNOPSIS
デモ配布に必要なAzureの基盤とGitHubの環境を初期設定します。
.PARAMETER ConfigPath
配布先とGitHub環境の定義を持つJSON構成ファイル。
.PARAMETER Preview
指定時はAzure・GitHubの設定を変更せず、what-if結果と予定する信頼条件・権限・環境設定を表示します。
.OUTPUTS
System.Object
初回設定の進捗、またはプレビューの結果。
.NOTES
許可済みのmain専用のカスタムブランチ規則は維持します。想定外の既存環境保護設定やOIDC形式を検出した場合は、設定を変更せず停止します。
#>
param(
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../infra/azure/demo.json'),
    [switch]$Preview
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'azure/Common.ps1')
$config = Read-AzureConfig $ConfigPath

<#
.SYNOPSIS
指定したロール割り当てが未作成の場合だけ追加します。
.PARAMETER PrincipalId
割り当ての対象となるサービスプリンシパルのオブジェクト識別子。
.PARAMETER Role
必要なAzureロール名。
.PARAMETER Scope
ロールを割り当てる具体的なAzureリソースの範囲。
.NOTES
既存の同一プリンシパル・ロール・範囲の割り当ては維持します。
#>
function Set-Role([string]$PrincipalId, [string]$Role, [string]$Scope) {
    $roleId = Invoke-Az role definition list --name $Role --query '[0].name' -o tsv
    $assignments = Invoke-Az role assignment list --scope $Scope --fill-principal-name false --fill-role-definition-name false -o json | ConvertFrom-Json
    $existing = @($assignments | Where-Object { $_.principalId -eq $PrincipalId -and ($_.roleDefinitionId.Split('/')[-1]) -eq $roleId -and $_.scope -eq $Scope })
    if ($existing.Count -eq 0) {
        Invoke-Az role assignment create --assignee-object-id $PrincipalId --assignee-principal-type ServicePrincipal --role $Role --scope $Scope --output none
    }
}

<#
.SYNOPSIS
JSON本文を必要とするGitHub APIの変更操作を実行します。
.PARAMETER Route
操作先を識別するGitHub APIのルート。
.PARAMETER Body
APIへ送るJSON本文のデータ。
.PARAMETER Method
使用するHTTPメソッド。
.NOTES
APIの応答は返さず、処理後に一時ファイルは残しません。CLIの失敗は呼び出し元へ例外として通知します。
#>
function Invoke-GitHubBody([string]$Route, [hashtable]$Body, [string]$Method) {
    Invoke-WithTemporaryJson -Data $Body -Depth 10 -Action {
        param([string]$JsonPath)
        Invoke-Gh api --method $Method $Route --input $JsonPath | Out-Null
    }
}

<#
.SYNOPSIS
現在のリポジトリ設定と対象環境に対応するOIDCの信頼条件を組み立てます。
.PARAMETER Config
対象GitHubリポジトリとEnvironmentの設定。
.OUTPUTS
System.String
対象のEnvironmentに対応する信頼条件文字列。
.NOTES
名前だけの旧形式とIDを含む形式を扱います。未対応のカスタム設定や必要情報の欠落は例外とします。
#>
function Get-OidcSubject($Config) {
    $oidc = Invoke-Gh api "repos/$($Config.githubRepository)/actions/oidc/customization/sub" | ConvertFrom-Json
    if (-not $oidc.use_default) { throw 'カスタムOIDC subjectはこのセットアップの対象外です。現在の信頼条件を確認してください。' }
    $prefix = $oidc.sub_claim_prefix
    if (-not $prefix) {
        if ($oidc.use_immutable_subject) { throw 'OIDC subjectのprefixを取得できませんでした。' }
        $prefix = "repo:$($Config.githubRepository)"
    }
    "$prefix`:environment:$($Config.githubEnvironment.Replace(':', '%3A'))"
}

<#
.SYNOPSIS
対象GitHub Environmentが設定済みか、新規作成が必要かを確認し、許可ブランチの既存状態を取得します。
.PARAMETER Config
対象となるGitHubリポジトリとEnvironmentを指定する構成。
.OUTPUTS
System.Collections.Hashtable
環境のルート、作成の要否、既存の許可ブランチ規則。
.NOTES
未作成なら新規作成の条件を返します。既存環境のカスタムブランチ規則が無効、mainブランチ以外の許可規則がある、または照会が失敗した場合は例外とし、ここでは設定を変更しません。
#>
function Get-EnvironmentSetup($Config) {
    $environmentRoute = "repos/$($Config.githubRepository)/environments/$([Uri]::EscapeDataString($Config.githubEnvironment))"
    $existingJson = & gh api $environmentRoute 2>$null
    $environmentStatus = $LASTEXITCODE
    if ($environmentStatus -ne 0) {
        $failure = $existingJson | ConvertFrom-Json
        if ($failure.status -ne [int][System.Net.HttpStatusCode]::NotFound) { throw 'GitHub Environmentの状態を取得できませんでした。' }
        return @{ Route = $environmentRoute; Create = $true; Policies = @{ branch_policies = @() } }
    }

    $environment = $existingJson | ConvertFrom-Json
    if (-not $environment.deployment_branch_policy.custom_branch_policies) {
        throw '既存GitHub Environmentの保護設定を維持するため停止しました。main専用のカスタムブランチ規則を確認してください。'
    }
    $policies = Invoke-Gh api "$environmentRoute/deployment-branch-policies" | ConvertFrom-Json
    if (@($policies.branch_policies | Where-Object { $_.name -ne 'main' -or $_.type -ne 'branch' }).Count -gt 0) {
        throw '既存Environmentにmain以外の許可規則があります。信頼範囲を確認してください。'
    }
    @{ Route = $environmentRoute; Create = $false; Policies = $policies }
}

<#
.SYNOPSIS
確認済みの状態に対し、Environmentとmainからの配布許可規則が不足していれば補います。既存の他の設定は変更しません。
.PARAMETER Setup
Get-EnvironmentSetupが返した既存状態と作成の要否。
#>
function Initialize-GitHubEnvironment($Setup) {
    if ($Setup.Create) {
        Invoke-GitHubBody $Setup.Route @{ deployment_branch_policy = @{ protected_branches = $false; custom_branch_policies = $true } } 'PUT'
    }
    if (@($Setup.Policies.branch_policies | Where-Object { $_.name -eq 'main' -and $_.type -eq 'branch' }).Count -eq 0) {
        Invoke-GitHubBody "$($Setup.Route)/deployment-branch-policies" @{ name = 'main'; type = 'branch' } 'POST'
    }
}

<#
.SYNOPSIS
Azureの必要なプロバイダー登録とリソースグループ・配布基盤の初期作成を行います。
.PARAMETER Config
対象リソースグループとAzureの配布設定。
.PARAMETER Template
配布基盤を定義したBicepファイル。
#>
function Initialize-AzureFoundation($Config, [string]$Template) {
    foreach ($provider in @('Microsoft.App', 'Microsoft.ContainerRegistry', 'Microsoft.ManagedIdentity', 'Microsoft.OperationalInsights', 'Microsoft.Storage')) {
        $state = Invoke-Az provider show --namespace $provider --query registrationState -o tsv
        if ($state -ne 'Registered') { Invoke-Az provider register --namespace $provider --wait --output none }
    }
    Invoke-Az group create --name $Config.resourceGroup --location $Config.location --output none
    Invoke-AzureTemplate -Config $Config -Template $Template -Name 'kizamu-foundation'
}

<#
.SYNOPSIS
イメージ取得用のマネージドIDに、指定レジストリのAcrPull権限を付与します。
.PARAMETER Config
対象リソースグループとイメージ取得用IDの設定。
.PARAMETER RegistryId
権限を付与する対象レジストリのリソースID。
#>
function Set-AzurePullPermission($Config, [string]$RegistryId) {
    $pullPrincipal = Invoke-Az identity show --resource-group $Config.resourceGroup --name $Config.pullIdentityName --query principalId -o tsv
    Set-Role $pullPrincipal 'AcrPull' $RegistryId
}

<#
.SYNOPSIS
配備用IDに対象リソースグループのContributor、指定レジストリのAcrPushと、指定されたGitHub環境の信頼関係を設定します。
.PARAMETER Config
対象リソースグループと配備用IDの設定。
.PARAMETER Identity
Azureから取得した配備用マネージドID。
.PARAMETER RegistryId
イメージ発行の対象となるレジストリのリソースID。
.PARAMETER Subject
確認済みの対象環境に対応するOIDC信頼条件。
#>
function Set-AzureDeploymentPermissions($Config, $Identity, [string]$RegistryId, [string]$Subject) {
    $groupId = Invoke-Az group show --name $Config.resourceGroup --query id -o tsv
    Set-Role $Identity.principalId 'Contributor' $groupId
    Set-Role $Identity.principalId 'AcrPush' $RegistryId
    Invoke-Az identity federated-credential create --resource-group $Config.resourceGroup --identity-name $Config.deploymentIdentityName --name 'github-actions' --issuer 'https://token.actions.githubusercontent.com' --subject $Subject --audiences 'api://AzureADTokenExchange' --output none
}

<#
.SYNOPSIS
配備先EnvironmentにAzure接続用の公開変数AZURE_CLIENT_ID、AZURE_TENANT_ID、AZURE_SUBSCRIPTION_IDを設定します。
.PARAMETER Config
変数を設定するGitHubリポジトリとEnvironmentの設定。
.PARAMETER Identity
配備に使用するマネージドID。
#>
function Set-GitHubAzureVariables($Config, $Identity) {
    $account = Invoke-Az account show --query '{subscription:id,tenant:tenantId}' -o json | ConvertFrom-Json
    foreach ($entry in @(
        @{ Name = 'AZURE_CLIENT_ID'; Value = $Identity.clientId },
        @{ Name = 'AZURE_TENANT_ID'; Value = $account.tenant },
        @{ Name = 'AZURE_SUBSCRIPTION_ID'; Value = $account.subscription }
    )) {
        Invoke-Gh variable set $entry.Name --repo $Config.githubRepository --env $Config.githubEnvironment --body $entry.Value
    }
}

$subject = Get-OidcSubject $config
$foundation = Join-Path $PSScriptRoot '../infra/azure/foundation.bicep'
$environmentSetup = Get-EnvironmentSetup $config

if ($Preview) {
    Invoke-AzureTemplate -Config $config -Template $foundation -Name 'kizamu-foundation' -Preview
    Write-Host "初回セットアップの信頼条件: $subject"
    Write-Host '権限: pull用IDにレジストリのAcrPull、CI用IDに対象グループのContributorとレジストリのAcrPush。'
    Write-Host 'GitHub Environmentはmainからのデプロイに限定し、Azureの識別子3件を変数へ設定します。'
    return
}

Initialize-GitHubEnvironment $environmentSetup
Initialize-AzureFoundation $config $foundation
$registryId = Invoke-Az acr show --name $config.registryName --query id -o tsv
Set-AzurePullPermission $config $registryId

$identity = Invoke-Az identity create --resource-group $config.resourceGroup --name $config.deploymentIdentityName --location $config.location -o json | ConvertFrom-Json
Set-AzureDeploymentPermissions $config $identity $registryId $subject
Set-GitHubAzureVariables $config $identity
Write-Host 'AzureとGitHubの初回セットアップが完了しました。'
