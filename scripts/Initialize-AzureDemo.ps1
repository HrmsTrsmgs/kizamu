#Requires -Version 7.0
param(
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../infra/azure/demo.json'),
    [switch]$Preview
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'azure/Common.ps1')
$config = Read-AzureConfig $ConfigPath

function Set-Role([string]$PrincipalId, [string]$Role, [string]$Scope) {
    $roleId = Invoke-Az role definition list --name $Role --query '[0].name' -o tsv
    $assignments = Invoke-Az role assignment list --scope $Scope --fill-principal-name false --fill-role-definition-name false -o json | ConvertFrom-Json
    $existing = @($assignments | Where-Object { $_.principalId -eq $PrincipalId -and ($_.roleDefinitionId.Split('/')[-1]) -eq $roleId -and $_.scope -eq $Scope })
    if ($existing.Count -eq 0) {
        Invoke-Az role assignment create --assignee-object-id $PrincipalId --assignee-principal-type ServicePrincipal --role $Role --scope $Scope --output none
    }
}

function Invoke-GitHubBody([string]$Route, [hashtable]$Body, [string]$Method) {
    $file = Join-Path ([IO.Path]::GetTempPath()) ([IO.Path]::GetRandomFileName() + '.json')
    try {
        $Body | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $file -Encoding utf8
        Invoke-Gh api --method $Method $Route --input $file | Out-Null
    } finally {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file -Force }
    }
}

# 実際のリポジトリ設定を読み、名前だけの旧形式とIDを含む形式の両方に対応する。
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

function Get-EnvironmentSetup($Config) {
    $environmentRoute = "repos/$($Config.githubRepository)/environments/$([Uri]::EscapeDataString($Config.githubEnvironment))"
    $existingJson = & gh api $environmentRoute 2>$null
    $environmentStatus = $LASTEXITCODE
    if ($environmentStatus -ne 0) {
        $failure = $existingJson | ConvertFrom-Json
        if ($failure.status -ne 404) { throw 'GitHub Environmentの状態を取得できませんでした。' }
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

function Initialize-GitHubEnvironment($Setup) {
    if ($Setup.Create) {
        Invoke-GitHubBody $Setup.Route @{ deployment_branch_policy = @{ protected_branches = $false; custom_branch_policies = $true } } 'PUT'
    }
    if (@($Setup.Policies.branch_policies | Where-Object { $_.name -eq 'main' -and $_.type -eq 'branch' }).Count -eq 0) {
        Invoke-GitHubBody "$($Setup.Route)/deployment-branch-policies" @{ name = 'main'; type = 'branch' } 'POST'
    }
}

function Initialize-AzureFoundation($Config, [string]$Template) {
    foreach ($provider in @('Microsoft.App', 'Microsoft.ContainerRegistry', 'Microsoft.ManagedIdentity', 'Microsoft.OperationalInsights')) {
        $state = Invoke-Az provider show --namespace $provider --query registrationState -o tsv
        if ($state -ne 'Registered') { Invoke-Az provider register --namespace $provider --wait --output none }
    }
    Invoke-Az group create --name $Config.resourceGroup --location $Config.location --output none
    Invoke-AzureTemplate -Config $Config -Template $Template -Name 'kizamu-foundation'
}

function Set-AzurePullPermission($Config, [string]$RegistryId) {
    $pullPrincipal = Invoke-Az identity show --resource-group $Config.resourceGroup --name $Config.pullIdentityName --query principalId -o tsv
    Set-Role $pullPrincipal 'AcrPull' $RegistryId
}

function Set-AzureDeploymentPermissions($Config, $Identity, [string]$RegistryId, [string]$Subject) {
    $groupId = Invoke-Az group show --name $Config.resourceGroup --query id -o tsv
    Set-Role $Identity.principalId 'Contributor' $groupId
    Set-Role $Identity.principalId 'AcrPush' $RegistryId
    Invoke-Az identity federated-credential create --resource-group $Config.resourceGroup --identity-name $Config.deploymentIdentityName --name 'github-actions' --issuer 'https://token.actions.githubusercontent.com' --subject $Subject --audiences 'api://AzureADTokenExchange' --output none
}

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
