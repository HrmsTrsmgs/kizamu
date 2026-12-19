#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

# CLIの代役だけを使い、照会から変更までの引数と順序を確認する。
$expected = [Collections.Generic.Queue[object]]::new()
$temporaryFiles = [Collections.Generic.List[string]]::new()
$repository = 'example/test'
$environment = 'ci:demo'
$environmentRoute = 'repos/example/test/environments/ci%3Ademo'
$oidcRoute = 'repos/example/test/actions/oidc/customization/sub'
$scriptPath = Join-Path $PSScriptRoot '../../scripts/Initialize-AzureDemo.ps1'
$foundation = Join-Path (Split-Path $scriptPath) '../infra/azure/foundation.bicep'

<#
.SYNOPSIS
期待する順番でCLIの呼び出しと終了状態を登録します。
.PARAMETER Command
照合するコマンド名と引数を並べた文字列。
.PARAMETER Result
CLIの代役が返す標準出力。
.PARAMETER ExitCode
CLIの終了コード。省略時は0。
.PARAMETER Body
一時JSONを渡すケースで照合するAPI要求本文。
#>
function Expect-Cli([string]$Command, $Result, [int]$ExitCode = 0, $Body) {
    $expected.Enqueue(@{ Command = $Command; Result = $Result; ExitCode = $ExitCode; Body = $Body })
}

<#
.SYNOPSIS
Azure・GitHubの実CLIを呼ばず、要求の引数・JSON本文・順序を照合します。
.PARAMETER Cli
呼び出したCLIを区別する名前。
.PARAMETER Arguments
検証対象から受け取ったCLIの引数列。
.OUTPUTS
System.Object
Expect-Cliで登録した標準出力。
.NOTES
JSON本文の検証対象項目を照合し、後で削除を確認できるよう使用された一時JSONのパスを記録します。終了コードには登録済みの値を反映し、期待と異なる要求は例外とします。
#>
function Invoke-FakeCli([string]$Cli, [object[]]$Arguments) {
    if ($expected.Count -eq 0) { throw "予期しない $Cli の呼び出しです: $Arguments" }
    $call = $expected.Dequeue()
    $parts = @($Arguments)
    foreach ($flag in @('--input', '--parameters')) {
        $index = [Array]::IndexOf($parts, $flag)
        if ($index -lt 0) { continue }
        $file = ([string]$parts[$index + 1]).TrimStart('@')
        $temporaryFiles.Add($file)
        $body = Get-Content -LiteralPath $file -Raw | ConvertFrom-Json
        if ($flag -eq '--input') {
            $expectedBody = $call.Body | ConvertFrom-Json
            if ($expectedBody.deployment_branch_policy) {
                $policy = $body.deployment_branch_policy
                if ($policy.protected_branches -ne $false -or $policy.custom_branch_policies -ne $true) { throw 'GitHubの環境保護規則が異なります。' }
            } elseif ($body.name -cne $expectedBody.name -or $body.type -cne $expectedBody.type) {
                throw 'GitHubの許可ブランチ規則が異なります。'
            }
        } elseif ($body.parameters.config.value.githubEnvironment -cne $environment) {
            throw 'Azureへのパラメーターに指定の構成がありません。'
        }
        $parts[$index + 1] = '<json>'
    }
    $templateIndex = [Array]::IndexOf($parts, '--template-file')
    if ($templateIndex -ge 0) {
        if ([IO.Path]::GetFullPath($parts[$templateIndex + 1]) -ne [IO.Path]::GetFullPath($foundation)) {
            throw '初期設定用Bicepの参照先が異なります。'
        }
        $parts[$templateIndex + 1] = '<foundation>'
    }
    $command = "$Cli $($parts -join ' ')"
    if ($command -cne $call.Command) { throw "呼び出し順序または引数が異なります。期待: $($call.Command) / 実際: $command" }
    $global:LASTEXITCODE = $call.ExitCode
    if ($null -ne $call.Result) { $call.Result }
}

<#
.SYNOPSIS
GitHub CLIの代役として、呼び出しが期待と一致することを確認し、登録済みの応答を返します。
.OUTPUTS
System.Object
該当する期待呼び出しに登録した応答。
#>
function Invoke-FakeGh { Invoke-FakeCli 'gh' $args }
<#
.SYNOPSIS
Azure CLIの代役として、呼び出しが期待と一致することを確認し、登録済みの応答を返します。
.OUTPUTS
System.Object
該当する期待呼び出しに登録した応答。
#>
function Invoke-FakeAz { Invoke-FakeCli 'az' $args }
# 既存のエイリアスがある環境でも必ず代役へ向け、実CLIを呼び出さない。
Set-Alias -Name gh -Value Invoke-FakeGh -Scope Local -Force
Set-Alias -Name az -Value Invoke-FakeAz -Scope Local -Force

<#
.SYNOPSIS
対象リポジトリのOIDC設定を照会する期待呼び出しを登録します。
.PARAMETER Response
照会結果として返すOIDC設定のテスト用JSON。
#>
function Expect-Oidc($Response) {
    Expect-Cli "gh api $oidcRoute" $Response
}

<#
.SYNOPSIS
対象GitHub Environmentの既存設定と、必要に応じて許可ブランチ規則を照会する期待値を登録します。
.PARAMETER Status
Environment照会のCLI終了コード。
.PARAMETER Response
Environmentの既存状態または未作成・失敗を返すテスト用応答。
.PARAMETER Policies
許可ブランチ規則の照会結果。空の場合は規則の照会を期待しません。
#>
function Expect-Environment([int]$Status, [string]$Response, [string]$Policies) {
    Expect-Cli "gh api $environmentRoute" $Response $Status
    if ($Policies) { Expect-Cli "gh api $environmentRoute/deployment-branch-policies" $Policies }
}

<#
.SYNOPSIS
ロール割り当ての既存状態に応じて不足しているときだけ作成する期待値を登録します。
.PARAMETER Principal
ロール割り当ての対象となるテスト用識別子。
.PARAMETER Role
期待するAzureロール名。
.PARAMETER Scope
割り当て先のテスト用リソース識別子。
.PARAMETER Existing
対象のロール割り当てが既に存在するケースならtrue。
#>
function Expect-Role([string]$Principal, [string]$Role, [string]$Scope, [bool]$Existing) {
    Expect-Cli "az role definition list --name $Role --query [0].name -o tsv" "role-$Role"
    $assignments = if ($Existing) {
        "[{`"principalId`":`"$Principal`",`"roleDefinitionId`":`"/definitions/role-$Role`",`"scope`":`"$Scope`"}]"
    } else { '[]' }
    Expect-Cli "az role assignment list --scope $Scope --fill-principal-name false --fill-role-definition-name false -o json" $assignments
    if (-not $Existing) {
        Expect-Cli "az role assignment create --assignee-object-id $Principal --assignee-principal-type ServicePrincipal --role $Role --scope $Scope --output none"
    }
}

<#
.SYNOPSIS
基盤・ID・権限・配備設定の初回セットアップを順に照合する期待呼び出しを登録します。
.PARAMETER ExistingRoles
必要なロール割り当てを既に持つケースならtrue。
.PARAMETER Registered
必要なプロバイダー登録が全て済んでいるケースならtrue。
#>
function Expect-AzureSetup([bool]$ExistingRoles, [bool]$Registered) {
    foreach ($provider in @('Microsoft.App', 'Microsoft.ContainerRegistry', 'Microsoft.ManagedIdentity', 'Microsoft.OperationalInsights', 'Microsoft.Storage')) {
        Expect-Cli "az provider show --namespace $provider --query registrationState -o tsv" ($Registered ? 'Registered' : 'NotRegistered')
        if (-not $Registered) { Expect-Cli "az provider register --namespace $provider --wait --output none" }
    }
    Expect-Cli 'az group create --name test-group --location test-location --output none'
    Expect-Cli 'az deployment group create --resource-group test-group --name kizamu-foundation --template-file <foundation> --parameters <json> --mode Incremental --output none'
    Expect-Cli 'az acr show --name test-registry --query id -o tsv' 'registry-id'
    Expect-Cli 'az identity show --resource-group test-group --name test-pull --query principalId -o tsv' 'pull-principal'
    Expect-Role 'pull-principal' 'AcrPull' 'registry-id' $ExistingRoles
    Expect-Cli 'az identity create --resource-group test-group --name test-deploy --location test-location -o json' '{"principalId":"deploy-principal","clientId":"client-id"}'
    Expect-Cli 'az group show --name test-group --query id -o tsv' 'group-id'
    Expect-Role 'deploy-principal' 'Contributor' 'group-id' $ExistingRoles
    Expect-Role 'deploy-principal' 'AcrPush' 'registry-id' $ExistingRoles
    Expect-Cli 'az identity federated-credential create --resource-group test-group --identity-name test-deploy --name github-actions --issuer https://token.actions.githubusercontent.com --subject repo:example/test:environment:ci%3Ademo --audiences api://AzureADTokenExchange --output none'
    Expect-Cli 'az account show --query {subscription:id,tenant:tenantId} -o json' '{"subscription":"subscription-id","tenant":"tenant-id"}'
    Expect-Cli "gh variable set AZURE_CLIENT_ID --repo $repository --env $environment --body client-id"
    Expect-Cli "gh variable set AZURE_TENANT_ID --repo $repository --env $environment --body tenant-id"
    Expect-Cli "gh variable set AZURE_SUBSCRIPTION_ID --repo $repository --env $environment --body subscription-id"
}

<#
.SYNOPSIS
初回セットアップのケースを実行して終了理由・CLI操作・一時JSONの削除を確認します。
.PARAMETER Preview
指定時はセットアップのプレビューを実行します。
.PARAMETER ExpectedError
期待する例外メッセージ。成功を期待する場合は空にします。
.OUTPUTS
System.Object
セットアップから受け取った通常出力と情報メッセージ。
.NOTES
期待と異なる終了理由、未実行の期待呼び出し、一時JSONの残存を例外として報告します。
#>
function Invoke-Setup([switch]$Preview, [string]$ExpectedError) {
    $failure = $null
    $output = @()
    try {
        $output = & $scriptPath -ConfigPath $configPath -Preview:$Preview 6>&1
    } catch {
        $failure = $_.Exception.Message
    }
    if ($failure -cne $ExpectedError -and ($failure -or $ExpectedError)) {
        throw "終了理由が異なります。期待: $ExpectedError / 実際: $failure"
    }
    if ($expected.Count -ne 0) { throw "未実行の呼び出しがあります: $($expected.Peek().Command)" }
    foreach ($file in $temporaryFiles) {
        if (Test-Path -LiteralPath $file) { throw 'CLIのために作成した一時JSONが残っています。' }
    }
    $temporaryFiles.Clear()
    $output
}

$configPath = [IO.Path]::GetTempFileName()
try {
    @{
        resourceGroup = 'test-group'; location = 'test-location'; registryName = 'test-registry'
        registrySku = 'test-sku'; environmentName = 'test-env'; logsName = 'test-logs'
        pullIdentityName = 'test-pull'; deploymentIdentityName = 'test-deploy'
        githubRepository = $repository; githubEnvironment = $environment
        apps = @{
            a = @{ name = 'a' }; b = @{ name = 'b' }; c = @{ name = 'c' }
            d = @{ name = 'd' }; e = @{ name = 'e' }; f = @{ name = 'f' }
        }
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $configPath -Encoding utf8

    $notFoundResponse = @{ status = [int][System.Net.HttpStatusCode]::NotFound } | ConvertTo-Json -Compress
    $notFoundTextResponse = @{ status = [string][int][System.Net.HttpStatusCode]::NotFound } | ConvertTo-Json -Compress
    $forbiddenResponse = @{ status = [int][System.Net.HttpStatusCode]::Forbidden } | ConvertTo-Json -Compress
    $forbiddenTextResponse = @{ status = [string][int][System.Net.HttpStatusCode]::Forbidden } | ConvertTo-Json -Compress

    $legacy = '{"use_default":true,"use_immutable_subject":false}'
    $immutable = '{"use_default":true,"use_immutable_subject":true,"sub_claim_prefix":"repo:example/test:123"}'
    $customPolicies = '{"deployment_branch_policy":{"custom_branch_policies":true}}'
    $mainOnly = '{"branch_policies":[{"name":"main","type":"branch"}]}'
    $noPolicies = '{"branch_policies":[]}'

    # Previewでも信頼条件と環境の状態を照会するが設定変更を行わない。
    foreach ($case in @(
        @{ Oidc = $legacy; Status = 1; Environment = $notFoundResponse; Policies = ''; Subject = 'repo:example/test:environment:ci%3Ademo' },
        @{ Oidc = $legacy; Status = 1; Environment = $notFoundTextResponse; Policies = ''; Subject = 'repo:example/test:environment:ci%3Ademo' },
        @{ Oidc = $immutable; Status = 0; Environment = $customPolicies; Policies = $mainOnly; Subject = 'repo:example/test:123:environment:ci%3Ademo' }
    )) {
        Expect-Oidc $case.Oidc
        Expect-Environment $case.Status $case.Environment $case.Policies
        Expect-Cli "az deployment group what-if --resource-group test-group --template-file <foundation> --parameters <json> --no-pretty-print --query changes[?changeType!='Ignore'].{resource:resourceId,change:changeType,properties:delta[].path} -o json" 'preview-result'
        $output = @(Invoke-Setup -Preview)
        if ($output -notcontains 'preview-result' -or ($output -join "`n") -notlike "*初回セットアップの信頼条件: $($case.Subject)*") {
            throw 'プレビューの出力または信頼条件が異なります。'
        }
    }
    Write-Output 'プレビューは既存・未作成のEnvironmentを照会し、変更せず信頼条件とwhat-if結果を表示します。'

    # 照会中に保護条件を満たさなければ、AzureやGitHubの変更へ進まない。
    foreach ($case in @(
        @{ Oidc = '{"use_default":false}'; Error = 'カスタムOIDC subjectはこのセットアップの対象外です。現在の信頼条件を確認してください。' },
        @{ Oidc = '{"use_default":true,"use_immutable_subject":true}'; Error = 'OIDC subjectのprefixを取得できませんでした。' },
        @{ Oidc = $legacy; Status = 1; Environment = $forbiddenResponse; Error = 'GitHub Environmentの状態を取得できませんでした。' },
        @{ Oidc = $legacy; Status = 1; Environment = $forbiddenTextResponse; Error = 'GitHub Environmentの状態を取得できませんでした。' },
        @{ Oidc = $legacy; Status = 0; Environment = '{"deployment_branch_policy":{"custom_branch_policies":false}}'; Error = '既存GitHub Environmentの保護設定を維持するため停止しました。main専用のカスタムブランチ規則を確認してください。' },
        @{ Oidc = $legacy; Status = 0; Environment = $customPolicies; Policies = '{"branch_policies":[{"name":"other","type":"branch"}]}'; Error = '既存Environmentにmain以外の許可規則があります。信頼範囲を確認してください。' },
        @{ Oidc = $legacy; Status = 0; Environment = $customPolicies; Policies = '{"branch_policies":[{"name":"main","type":"tag"}]}'; Error = '既存Environmentにmain以外の許可規則があります。信頼範囲を確認してください。' }
    )) {
        Expect-Oidc $case.Oidc
        if ($case.ContainsKey('Environment')) { Expect-Environment $case.Status $case.Environment $case.Policies }
        Invoke-Setup -ExpectedError $case.Error
    }
    Write-Output '照会の失敗と対象外の信頼条件を区別し、設定操作を開始せず停止します。'

    foreach ($case in @(
        @{ Create = $true; AddMain = $true; Registered = $false; ExistingRoles = $false },
        @{ Create = $false; AddMain = $true; Registered = $true; ExistingRoles = $true },
        @{ Create = $false; AddMain = $false; Registered = $true; ExistingRoles = $true }
    )) {
        Expect-Oidc $legacy
        if ($case.Create) {
            Expect-Environment 1 $notFoundResponse
            Expect-Cli "gh api --method PUT $environmentRoute --input <json>" 'discarded-github-output' -Body '{"deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}}'
        } else {
            Expect-Environment 0 $customPolicies ($case.AddMain ? $noPolicies : $mainOnly)
        }
        if ($case.AddMain) {
            Expect-Cli "gh api --method POST $environmentRoute/deployment-branch-policies --input <json>" 'discarded-github-output' -Body '{"name":"main","type":"branch"}'
        }
        Expect-AzureSetup $case.ExistingRoles $case.Registered
        $output = Invoke-Setup
        if (($output -join "`n") -notlike '*AzureとGitHubの初回セットアップが完了しました。*' -or $output -contains 'discarded-github-output') {
            throw '初回セットアップの表示またはGitHubの出力抑制が異なります。'
        }
    }
    Write-Output '環境・main規則・プロバイダー・ロールの既存状態に応じて必要な操作だけを実行します。'

    Expect-Oidc $legacy
    Expect-Environment 1 $notFoundResponse
    Expect-Cli "gh api --method PUT $environmentRoute --input <json>" -ExitCode 1 -Body '{"deployment_branch_policy":{"protected_branches":false,"custom_branch_policies":true}}'
    Invoke-Setup -ExpectedError 'GitHub CLIが失敗しました: gh api'
    Expect-Oidc $legacy
    Expect-Environment 0 $customPolicies $mainOnly
    Expect-Cli 'az provider show --namespace Microsoft.App --query registrationState -o tsv' -ExitCode 1
    Invoke-Setup -ExpectedError 'Azure CLIが失敗しました: az provider show'
    Write-Output 'GitHubまたはAzureの設定操作に失敗した場合は後続操作を実行せず一時JSONを削除します。'
} finally {
    [IO.File]::Delete($configPath)
}
