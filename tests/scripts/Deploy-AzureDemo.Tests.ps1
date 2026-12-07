#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

# 実CLI/HTTPを使わずに配備の順序とイメージ参照を照合する。
$expected = [Collections.Generic.Queue[object]]::new()
$temporaryFiles = [Collections.Generic.List[string]]::new()
$authDirectories = [Collections.Generic.List[string]]::new()
$deployScript = Join-Path $PSScriptRoot '../../scripts/Deploy-AzureDemo.ps1'
$publishScript = Join-Path $PSScriptRoot '../../scripts/Publish-AzureImages.ps1'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$registry = 'registry.example.invalid'
$tag = 'test-image'
$clientId = 'fixture.apps.googleusercontent.com'
$distribution = 'FixtureLinux'
$dockerRoot = if ($IsWindows) { '/fixture/root' } else { $root }
$rows = @(
    @{ Key = 'aspnetApi'; Repository = 'kizamu-api'; Dockerfile = 'src/backends/aspnetcore/Dockerfile'; PreviewName = 'aspnet-app'; Google = $false },
    @{ Key = 'nodeApi'; Repository = 'kizamu-node-api'; Dockerfile = 'src/backends/node/Dockerfile'; PreviewName = 'node-app'; Google = $false },
    @{ Key = 'blazor'; Repository = 'kizamu-web'; Dockerfile = 'src/frontends/dotnet/blazor/Dockerfile'; PreviewName = 'blazor-aspnet-app'; Google = $true },
    @{ Key = 'react'; Repository = 'kizamu-react'; Dockerfile = 'src/frontends/typescript/react/Dockerfile'; PreviewName = 'react-aspnet-app'; Google = $true }
)
$publicApps = @('blazor-aspnet-app', 'blazor-node-app', 'react-aspnet-app', 'react-node-app')
$taggedImages = @{}
$currentImages = @{}
foreach ($row in $rows) {
    $taggedImages[$row.Key] = "$registry/$($row.Repository):$tag"
    $currentImages[$row.Key] = "existing.example.invalid/$($row.Repository):current"
}

function Expect-Call([string]$Command, $Result, [int]$ExitCode = 0) {
    $expected.Enqueue(@{ Command = $Command; Result = $Result; ExitCode = $ExitCode })
}

function Complete-Call([string]$Command) {
    if ($expected.Count -eq 0) { throw "予期しない呼び出し: $Command" }
    $call = $expected.Dequeue()
    if ($call.Command -cne $Command) { throw "呼び出し順序または引数が異なります。期待: $($call.Command) / 実際: $Command" }
    $global:LASTEXITCODE = $call.ExitCode
    if ($null -ne $call.Result) { $call.Result }
}

function Invoke-FakeAz {
    $parts = @($args)
    $templateIndex = [Array]::IndexOf($parts, '--template-file')
    if ($templateIndex -ge 0) {
        $template = Split-Path $parts[$templateIndex + 1] -Leaf
        if ([IO.Path]::GetFullPath($parts[$templateIndex + 1]) -ne [IO.Path]::GetFullPath((Join-Path $root "infra/azure/$template"))) {
            throw 'Bicepの参照先が異なります。'
        }
        $parts[$templateIndex + 1] = $template
        $parametersIndex = [Array]::IndexOf($parts, '--parameters')
        $file = ([string]$parts[$parametersIndex + 1]).TrimStart('@')
        $temporaryFiles.Add($file)
        $parameters = (Get-Content -LiteralPath $file -Raw | ConvertFrom-Json).parameters
        if (($parameters.config.value | ConvertTo-Json -Depth 20 -Compress) -cne (Get-Content -LiteralPath $configPath -Raw | ConvertFrom-Json | ConvertTo-Json -Depth 20 -Compress)) {
            throw 'Bicepに渡す構成が異なります。'
        }
        if ($template -eq 'apps.bicep') {
            $images = $parameters.images.value
            if ($images.PSObject.Properties.Name.Count -ne 4 -or $parameters.googleClientId.value -cne $clientId) { throw '配備に渡すイメージ数またはクライアントIDが異なります。' }
            foreach ($key in $expectedImages.Keys) {
                if ($images.$key -cne $expectedImages[$key]) { throw "配備するイメージの対応が異なります: $key" }
            }
        }
        $parts[$parametersIndex + 1] = '<json>'
    }
    Complete-Call "az $($parts -join ' ')"
}

function Register-AuthDirectory([string]$Path) {
    $fullPath = [IO.Path]::GetFullPath($Path)
    $parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    if ([IO.Path]::GetDirectoryName($fullPath) -ne $parent -or (Split-Path $fullPath -Leaf) -notlike 'kizamu-acr-*' -or -not (Test-Path -LiteralPath $fullPath)) {
        throw 'テストで作成した認証用一時領域ではありません。'
    }
    if (-not $authDirectories.Contains($fullPath)) { $authDirectories.Add($fullPath) }
}

function Invoke-FakeDocker([object[]]$Arguments, [object[]]$LoginInput) {
    $parts = @($Arguments)
    if ($parts[0] -ceq 'build') {
        $context = [string]$parts[-1]
        if (($IsWindows -and $context -cne '/fixture/release') -or
            (-not $IsWindows -and (Split-Path $context -Leaf) -cnotlike 'kizamu-release-*')) {
            throw 'リリースバンドルのビルドパスが異なります。'
        }
        $parts[2] = ([string]$parts[2]).Replace($context, '<release>')
        $parts[-1] = '<release>'
        Complete-Call "docker $($parts -join ' ')"
        $buildDirectory = if ($IsWindows) { $releaseBundleBuildFixture.ContextPath } else { $context }
        $manifest = Get-Content -LiteralPath (Join-Path $buildDirectory 'release.json') -Raw -Encoding utf8 | ConvertFrom-Json -AsHashtable
        $releaseBundleBuildFixture.Images = $manifest.images
        return
    }
    if ($parts[0] -ne '--config') { throw 'Dockerに隔離した認証領域が指定されていません。' }
    if ($IsWindows) {
        if ($parts[1] -cne '/fixture/auth') { throw 'WSLの認証パスが異なります。' }
    } else {
        Register-AuthDirectory $parts[1]
    }
    $parts[1] = '<auth>'
    if ($parts[2] -eq 'login') {
        if ($LoginInput.Count -ne 1 -or $LoginInput[0] -cne 'fixture-login-input') { throw 'ログイン入力が異なります。' }
    }
    $parts = @($parts | ForEach-Object { ([string]$_).Replace($dockerRoot, '<root>') })
    Complete-Call "docker $($parts -join ' ')"
}

function Invoke-FakeWsl {
    if (($args[0..1] -join ' ') -cne "-d $distribution") { throw 'WSLディストリビューションの指定が異なります。' }
    # 直書きの -- はPowerShell関数の呼び出しでは消費されるが、配列から渡す場合は残る。
    $commandIndex = if ($args[2] -ceq '--') { 3 } else { 2 }
    $command = @($args[$commandIndex..($args.Count-1)])
    if ($command[0] -eq 'wslpath') {
        if ($command[1] -ne '-a') { throw 'WSLへのパス変換引数が異なります。' }
        if ($command[2] -ceq $root.Replace('\', '/')) {
            Complete-Call 'wslpath <root>'
        } elseif ((Split-Path $command[2] -Leaf) -clike 'kizamu-release-*') {
            $releaseBundleBuildFixture.ContextPath = $command[2]
            Complete-Call 'wslpath <release>'
        } else {
            Register-AuthDirectory $command[2]
            Complete-Call 'wslpath <auth>'
        }
    } elseif ($command[0] -eq 'docker') {
        Invoke-FakeDocker -Arguments @($command[1..($command.Count-1)]) -LoginInput @($input)
    } else {
        throw '予期しないWSLの呼び出しです。'
    }
}

function Invoke-FakeNativeDocker {
    Invoke-FakeDocker -Arguments $args -LoginInput @($input)
}

function Invoke-FakeWebRequest([string]$Uri, [int]$TimeoutSec) {
    Complete-Call "web $Uri $TimeoutSec"
}

function Invoke-FakeRestMethod([string]$Uri, [int]$TimeoutSec) {
    Complete-Call "rest $Uri $TimeoutSec"
}

function Invoke-FakeSleep([int]$Seconds) {
    Complete-Call "sleep $Seconds"
}

# エイリアスが環境に存在する場合も、実CLI・通信コマンドへは到達させない。
Set-Alias -Name az -Value Invoke-FakeAz -Scope Local -Force
Set-Alias -Name wsl.exe -Value Invoke-FakeWsl -Scope Local -Force
Set-Alias -Name docker -Value Invoke-FakeNativeDocker -Scope Local -Force
Set-Alias -Name Invoke-WebRequest -Value Invoke-FakeWebRequest -Scope Local -Force
Set-Alias -Name Invoke-RestMethod -Value Invoke-FakeRestMethod -Scope Local -Force
Set-Alias -Name Start-Sleep -Value Invoke-FakeSleep -Scope Local -Force

function Expect-Template([string]$Name, [bool]$Preview, [int]$ExitCode = 0) {
    if ($Preview) {
        Expect-Call "az deployment group what-if --resource-group test-group --template-file $Name.bicep --parameters <json> --no-pretty-print --query changes[?changeType!='Ignore'].{resource:resourceId,change:changeType,properties:delta[].path} -o json" "plan-$Name" -ExitCode $ExitCode
    } else {
        Expect-Call "az deployment group create --resource-group test-group --name kizamu-$Name --template-file $Name.bicep --parameters <json> --mode Incremental --output none" -ExitCode $ExitCode
    }
}

function Expect-ExistingImages {
    foreach ($row in $rows) {
        Expect-Call "az acr repository show --name test-registry --image $($row.Repository):$tag --output none"
    }
}

function Expect-Registry {
    Expect-Call 'az acr show --name test-registry --query loginServer -o tsv' $registry
}

function Expect-Publish([switch]$BuildFailure, [switch]$PushFailure, [switch]$LoginFailure, [switch]$RootPathFailure, [switch]$AuthPathFailure, [string]$ImageTag = $tag) {
    Expect-Registry
    if ($IsWindows) {
        if ($RootPathFailure) { Expect-Call 'wslpath <root>' -ExitCode 7; return }
        Expect-Call 'wslpath <root>' '/fixture/root'
        if ($AuthPathFailure) { Expect-Call 'wslpath <auth>' -ExitCode 7; return }
        Expect-Call 'wslpath <auth>' '/fixture/auth'
    }
    Expect-Call 'az acr login --name test-registry --expose-token --query accessToken -o tsv' 'fixture-login-input'
    $loginCommand = "docker --config <auth> login $registry --username 00000000-0000-0000-0000-000000000000 --password-stdin"
    if ($LoginFailure) { Expect-Call $loginCommand -ExitCode 7; return }
    Expect-Call $loginCommand 'mock-login-output'
    foreach ($row in $rows) {
        $target = "$registry/$($row.Repository):$ImageTag"
        $build = "docker --config <auth> build --file <root>/$($row.Dockerfile) --tag $target"
        if ($row.Google) { $build += " --build-arg GOOGLE_CLIENT_ID=$clientId" }
        if ($BuildFailure) {
            Expect-Call "$build <root>" -ExitCode 7
            return
        }
        Expect-Call "$build <root>" "mock-build-$($row.Key)"
        if ($PushFailure) {
            Expect-Call "docker --config <auth> push $target" -ExitCode 7
            return
        }
        Expect-Call "docker --config <auth> push $target" "mock-push-$($row.Key)"
    }
}

# 既存イメージの照合からアプリ配備までの共通手順を期待値として登録する。
function Expect-ExistingImageDeployment([int]$AppExitCode = 0) {
    Expect-ExistingImages
    Expect-Template 'foundation' $false
    Expect-Registry
    Expect-Template 'apps' $false -ExitCode $AppExitCode
}

# 最初の公開画面が指定したHTTP状態を返し続け、既定間隔で再試行する場合の呼び出し。
function Expect-PublicHealthFailure([string]$App, [int]$StatusCode, [int]$Attempts) {
    Expect-Call "az containerapp show --resource-group test-group --name $App --query properties.configuration.ingress.fqdn -o tsv" "$App.example.invalid"
    for ($attempt = 0; $attempt -lt $Attempts; $attempt++) {
        Expect-Call "web https://$App.example.invalid/ 60" @{ StatusCode = $StatusCode; Content = 'Kizamu' }
        if ($attempt -lt ($Attempts - 1)) { Expect-Call 'sleep 5' }
    }
}

function Expect-PublicHealthChecks {
    foreach ($app in $publicApps) {
        Expect-Call "az containerapp show --resource-group test-group --name $app --query properties.configuration.ingress.fqdn -o tsv" "$app.example.invalid"
        Expect-Call "web https://$app.example.invalid/ 60" @{ StatusCode = [int][System.Net.HttpStatusCode]::OK; Content = 'Kizamu' }
        Expect-Call "rest https://$app.example.invalid/api/health 60" @{ status = 'ok' }
    }
}

function Invoke-DeploymentCase([hashtable]$Options, [string]$ExpectedError, [switch]$Publish) {
    $failure = $null
    $output = @()
    try {
        if ($Publish) {
            $output = & $publishScript -ConfigPath $configPath -GoogleClientId $clientId -Distribution $distribution @Options 6>&1
        } else {
            $output = & $deployScript -ConfigPath $configPath -GoogleClientId $clientId -Distribution $distribution @Options 6>&1
        }
    } catch {
        $failure = $_.Exception.Message
    }
    if ($failure -cne $ExpectedError -and ($failure -or $ExpectedError)) { throw "終了理由が異なります。期待: $ExpectedError / 実際: $failure" }
    if ($expected.Count -ne 0) { throw "未実行の呼び出しがあります: $($expected.Peek().Command)" }
    foreach ($file in $temporaryFiles) {
        if (Test-Path -LiteralPath $file) { throw 'Bicepへ渡した一時JSONが残っています。' }
    }
    foreach ($directory in $authDirectories) {
        if (Test-Path -LiteralPath $directory) { throw 'Docker用認証領域が残っています。' }
    }
    $temporaryFiles.Clear()
    $authDirectories.Clear()
    $output
}

function Expect-ApplicationImageDigests([string]$ImageTag, [hashtable]$Digests) {
    foreach ($row in $rows) {
        Expect-Call "az acr repository show --name test-registry --image $($row.Repository):$ImageTag --query digest -o tsv" $Digests[$row.Key]
    }
}

function Expect-ReleaseBundleBuild([string]$LocalBundleImage) {
    if ($IsWindows) { Expect-Call 'wslpath <release>' '/fixture/release' }
    Expect-Call "docker build --file <release>/Dockerfile --tag $LocalBundleImage <release>"
}

function Test-PublishIncludesReleaseBundleAfterApplicationImages {
    $commit = '0123456789abcdef0123456789abcdef01234567'
    $applicationTag = "release-$commit"
    $localBundleImage = "kizamu-release:$commit"
    $registryBundleImage = "$registry/$localBundleImage"
    $digests = @{
        aspnetApi = 'sha256:' + ('1' * 64)
        nodeApi = 'sha256:' + ('2' * 64)
        blazor = 'sha256:' + ('3' * 64)
        react = 'sha256:' + ('4' * 64)
    }
    $expectedReferences = @{
        aspnetApi = "kizamu-api@$($digests.aspnetApi)"
        nodeApi = "kizamu-node-api@$($digests.nodeApi)"
        blazor = "kizamu-web@$($digests.blazor)"
        react = "kizamu-react@$($digests.react)"
    }
    ArrangeForTest-PublishIncludesReleaseBundleAfterApplicationImages -Test {
        Expect-Publish -ImageTag $applicationTag
        Expect-ApplicationImageDigests $applicationTag $digests
        Expect-ReleaseBundleBuild $localBundleImage
        Expect-Call "docker --config <auth> tag $localBundleImage $registryBundleImage"
        Expect-Call "docker --config <auth> push $registryBundleImage"

        Invoke-DeploymentCase @{ ImageTag = $commit; ReferenceArchive = $releaseBundleBuildFixture.ReferenceArchive } -Publish | Out-Null

        $references = $releaseBundleBuildFixture.Images
        if ($references.Count -ne $expectedReferences.Count) { throw 'リリースバンドルのイメージ参照数が異なります。' }
        foreach ($key in $expectedReferences.Keys) {
            if ($references[$key] -cne $expectedReferences[$key]) { throw "リリースバンドルのイメージ参照が異なります: $key" }
        }
    }
    Write-Output '参照用ZIP付きの公開では、4イメージをpushしてダイジェストを照合した後、同じコミットのリリースバンドルをpushします。'
}

function ArrangeForTest-PublishIncludesReleaseBundleAfterApplicationImages {
    param([scriptblock]$Test)

    $archivePath = Join-Path ([IO.Path]::GetTempPath()) ("{0}.zip" -f [guid]::NewGuid())
    try {
        $archive = [IO.Compression.ZipFile]::Open($archivePath, [IO.Compression.ZipArchiveMode]::Create)
        try {
            $null = $archive.CreateEntry('index.html')
        } finally {
            $archive.Dispose()
        }
        $releaseBundleBuildFixture = @{ ReferenceArchive = $archivePath; ContextPath = $null; Images = $null }

        & $Test
    } finally {
        [IO.File]::Delete($archivePath)
    }
}

$configPath = [IO.Path]::GetTempFileName()
try {
    @{
        resourceGroup = 'test-group'; location = 'test-location'; registryName = 'test-registry'
        registrySku = 'test-sku'; environmentName = 'test-env'; logsName = 'test-logs'
        pullIdentityName = 'test-pull'; deploymentIdentityName = 'test-deploy'
        githubRepository = 'example/test'; githubEnvironment = 'preview'
        apps = @{
            aspnetApi = @{ name = 'aspnet-app' }; nodeApi = @{ name = 'node-app' }
            blazorAspnet = @{ name = 'blazor-aspnet-app' }; blazorNode = @{ name = 'blazor-node-app' }
            reactAspnet = @{ name = 'react-aspnet-app' }; reactNode = @{ name = 'react-node-app' }
        }
    } | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $configPath -Encoding utf8

    $expectedImages = $taggedImages
    foreach ($useExisting in @($false, $true)) {
        if ($useExisting) { Expect-ExistingImages }
        Expect-Template 'foundation' $true
        Expect-Registry
        Expect-Template 'apps' $true
        $output = @(Invoke-DeploymentCase @{ ImageTag = $tag; Preview = $true; UseExistingImages = $useExisting })
        if (($output -join ',') -cne 'plan-foundation,plan-apps') { throw 'タグ指定時のプレビュー出力が異なります。' }
    }
    Write-Output 'タグ指定のプレビューは指定した4イメージを参照し、既存イメージ指定時だけ事前照合します。'

    $expectedImages = $currentImages
    Expect-Template 'foundation' $true
    foreach ($row in $rows) {
        Expect-Call "az containerapp show --resource-group test-group --name $($row.PreviewName) --query properties.template.containers[0].image -o tsv" $currentImages[$row.Key]
    }
    Expect-Template 'apps' $true
    $output = @(Invoke-DeploymentCase @{ Preview = $true })
    if (($output -join ',') -cne 'plan-foundation,plan-apps') { throw 'タグなしのプレビュー出力が異なります。' }
    Write-Output 'タグなしのプレビューは各種別の既存の4イメージをそのまま参照します。'

    $expectedImages = $taggedImages
    Expect-ExistingImageDeployment
    Expect-PublicHealthChecks
    $output = @(Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true })
    if (($output -join ' ') -notlike '*react-node-app OK https://react-node-app.example.invalid*') { throw '公開経路の確認結果がありません。' }
    Write-Output '既存イメージを照合して配備する場合はビルド・pushせず4公開画面を順に確認します。'

    Expect-ExistingImageDeployment
    Expect-PublicHealthFailure 'blazor-aspnet-app' ([int][System.Net.HttpStatusCode]::NoContent) 6
    Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true } -ExpectedError 'blazor-aspnet-app の公開経路を確認できませんでした: 画面の応答が不正です。'
    Write-Output 'HTTP OK以外の画面応答では従来どおり再試行し、失敗を報告します。'

    Expect-Template 'foundation' $false
    Expect-Registry
    Expect-Publish
    Expect-Template 'apps' $false
    Expect-PublicHealthChecks
    $output = @(Invoke-DeploymentCase @{ ImageTag = $tag })
    if ($output -notcontains 'mock-login-output') { throw 'Dockerログインの出力が転送されていません。' }
    foreach ($row in $rows) {
        if ($output -notcontains "mock-build-$($row.Key)" -or $output -notcontains "mock-push-$($row.Key)") { throw 'ビルドまたはpushの出力が転送されていません。' }
    }
    Write-Output '通常配備では4イメージを順にビルド・pushし、画面用2件だけにGoogle設定を渡します。'

    Test-PublishIncludesReleaseBundleAfterApplicationImages

    Expect-Template 'foundation' $true -ExitCode 7
    Invoke-DeploymentCase @{ Preview = $true } -ExpectedError 'Azure CLIが失敗しました: az deployment group'
    Expect-ExistingImageDeployment -AppExitCode 7
    Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true } -ExpectedError 'Azure CLIが失敗しました: az deployment group'
    Write-Output 'プレビュー・配備のBicep操作で失敗した場合も、一時JSONを削除してCLIの例外を返します。'

    Expect-Publish -BuildFailure
    Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'Dockerが失敗しました: build'
    Expect-Publish -PushFailure
    Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'Dockerが失敗しました: push'
    Expect-Publish -LoginFailure
    Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'レジストリへのサインインに失敗しました。'
    if ($IsWindows) {
        # ルートの変換失敗は認証パスをCLIへ渡す前なので、作成前後で一時領域の追加がないことを確認する。
        $previous = @(Get-ChildItem -LiteralPath ([IO.Path]::GetTempPath()) -Directory -Filter 'kizamu-acr-*' | Select-Object -ExpandProperty FullName)
        Expect-Publish -RootPathFailure
        Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'WSLのビルドパスを取得できませんでした。'
        $remaining = @(Get-ChildItem -LiteralPath ([IO.Path]::GetTempPath()) -Directory -Filter 'kizamu-acr-*' | Where-Object { $_.FullName -notin $previous })
        if ($remaining.Count -ne 0) { throw 'ルートの変換失敗後に認証領域が残っています。' }
        Expect-Publish -AuthPathFailure
        Invoke-DeploymentCase @{ ImageTag = $tag } -Publish -ExpectedError 'WSLの認証パスを取得できませんでした。'
    }
    Expect-Call "az acr repository show --name test-registry --image kizamu-api:$tag --output none" -ExitCode 1
    Invoke-DeploymentCase @{ ImageTag = $tag; UseExistingImages = $true } -ExpectedError 'Azure CLIが失敗しました: az acr repository'
    Invoke-DeploymentCase @{ Preview = $true; UseExistingImages = $true } -ExpectedError '既存イメージの指定にはImageTagが必要です。'
    Invoke-DeploymentCase @{} -ExpectedError 'デプロイにはImageTagを指定してください。'
    Write-Output '照合・パス変換・ログイン・ビルド・pushの失敗時とタグ欠落時は後続処理を行わず、生成した一時領域を片付けます。'
} finally {
    [IO.File]::Delete($configPath)
}
