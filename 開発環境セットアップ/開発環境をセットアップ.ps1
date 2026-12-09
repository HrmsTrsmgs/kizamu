#Requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('Standard', 'CSharp', 'TypeScript', 'Ruby', 'VisualStudio')]
    [string] $Profile = 'Standard',
    [switch] $Plan,
    [switch] $NoInstall,
    [switch] $NoEditor
)

$ErrorActionPreference = 'Stop'
$repositoryRoot = Split-Path $PSScriptRoot -Parent
$projectSettingsPath = Join-Path $PSScriptRoot 'Project.psd1'

function Get-ProjectSettings {
    if (-not (Test-Path -LiteralPath $projectSettingsPath -PathType Leaf)) {
        throw 'このリポジトリ用の設定 Project.psd1 がありません。'
    }
    Import-PowerShellDataFile -LiteralPath $projectSettingsPath
}

function Get-SetupPlan($settings, [string] $selectedProfile) {
    Assert-ProfileSettings $settings $selectedProfile
    $commonPackages = @(
        'Microsoft.PowerShell', 'Git.Git', 'GitHub.cli',
        'BurntSushi.ripgrep.MSVC', 'Microsoft.VisualStudioCode'
    )
    $commonExtensions = @('MS-CEINTL.vscode-language-pack-ja', 'ms-vscode.PowerShell')
    $packages = [System.Collections.Generic.List[string]]::new()
    $extensions = [System.Collections.Generic.List[string]]::new()
    $steps = [System.Collections.Generic.List[string]]::new()

    if ($selectedProfile -eq 'VisualStudio') {
        $packages.Add('Microsoft.VisualStudio.Community')
    }
    else {
        foreach ($package in $commonPackages) { $packages.Add($package) }
        foreach ($extension in $commonExtensions) { $extensions.Add($extension) }
        $standardLanguages = if ($selectedProfile -eq 'Standard') { @($settings.Standard) } else { @() }
        foreach ($language in $standardLanguages) {
            switch -CaseSensitive ($language) {
                'CSharp' {
                    Add-CSharpPlan $packages $extensions $steps $settings
                }
                'TypeScript' {
                    Add-TypeScriptPlan $extensions $steps
                }
                'Ruby' {
                    Add-RubyPlan $packages $steps
                }
                default { throw "Standard に未知の言語プロファイルがあります: $language" }
            }
        }
        if ($selectedProfile -ne 'Standard') {
            switch ($selectedProfile) {
                'CSharp' { Add-CSharpPlan $packages $extensions $steps $settings }
                'TypeScript' { Add-TypeScriptPlan $extensions $steps }
                'Ruby' { Add-RubyPlan $packages $steps }
            }
        }
        if ($settings.PowerShellTests) { $steps.Add('PowerShellTests') }
    }

    $nodeInstaller = $null
    if ($steps.Contains('TypeScript')) {
        $version = $settings.TypeScript.NodeVersion
        $architecture = [System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString().ToLowerInvariant()
        if ($architecture -notin @('x64', 'arm64')) { throw 'Node.jsのセットアップには64ビットWindowsが必要です。' }
        $nodeInstaller = "https://nodejs.org/dist/v$version/node-v$version-$architecture.msi"
    }

    [pscustomobject]@{
        Profile = $selectedProfile
        Packages = [string[]] $packages.ToArray()
        Extensions = [string[]] $extensions.ToArray()
        Steps = [string[]] $steps.ToArray()
        NodeInstaller = $nodeInstaller
    }
}

function Assert-ProfileSettings($settings, [string] $selectedProfile) {
    if ($selectedProfile -eq 'Standard') {
        if (-not $settings.ContainsKey('Standard') -or $settings.Standard -isnot [array]) {
            throw 'Project.psd1 の Standard に言語プロファイルID配列がありません。'
        }
        $requiredProfiles = @($settings.Standard | Where-Object { $_ })
    }
    else { $requiredProfiles = @($selectedProfile) }
    foreach ($requiredProfile in $requiredProfiles) {
        if (-not $settings.ContainsKey($requiredProfile)) {
            throw "Project.psd1 で $requiredProfile は未設定です。"
        }
        $configuration = $settings[$requiredProfile]
        switch ($requiredProfile) {
            'CSharp' {
                if (-not $configuration.Solution) { throw 'Project.psd1 の CSharp.Solution がありません。' }
            }
            'TypeScript' {
                if ($configuration.NodeVersion -notmatch '^\d+\.\d+\.\d+$') {
                    throw 'Project.psd1 の TypeScript.NodeVersion に Node.js のバージョンを指定してください。'
                }
            }
            'Ruby' {
                if (-not $configuration.Directory) { throw 'Project.psd1 の Ruby.Directory がありません。' }
            }
            'VisualStudio' {
                if (-not ($configuration.Workload -is [string]) -or -not $configuration.Workload) {
                    throw 'Project.psd1 の VisualStudio.Workload にワークロードID文字列がありません。'
                }
            }
            default { throw "Standard に未知の言語プロファイルがあります: $requiredProfile" }
        }
    }
}

function Add-CSharpPlan($packages, $extensions, $steps, $settings) {
    if (-not $packages.Contains('Microsoft.DotNet.SDK.11')) { $packages.Add('Microsoft.DotNet.SDK.11') }
    if (-not $extensions.Contains('ms-dotnettools.csdevkit')) { $extensions.Add('ms-dotnettools.csdevkit') }
    if (-not $steps.Contains('CSharp')) { $steps.Add('CSharp') }
}

function Add-TypeScriptPlan($extensions, $steps) {
    if (-not $extensions.Contains('dbaeumer.vscode-eslint')) { $extensions.Add('dbaeumer.vscode-eslint') }
    if (-not $steps.Contains('TypeScript')) { $steps.Add('TypeScript') }
}

function Add-RubyPlan($packages, $steps) {
    if (-not $packages.Contains('RubyInstallerTeam.RubyWithDevKit.3.4')) { $packages.Add('RubyInstallerTeam.RubyWithDevKit.3.4') }
    if (-not $steps.Contains('Ruby')) { $steps.Add('Ruby') }
}

function Invoke-NativeStep([string] $stepName, [string] $command, [string[]] $arguments) {
    Write-Output "開始: $stepName"
    & $command @arguments
    if ($LASTEXITCODE -ne 0) { throw "工程 '$stepName' が終了コード $LASTEXITCODE で失敗しました。" }
}

function Refresh-ProcessPath {
    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User') -split [IO.Path]::PathSeparator
    $machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine') -split [IO.Path]::PathSeparator
    $pathEntries = @($env:Path -split [IO.Path]::PathSeparator) + @($machinePath) + @($userPath) | Where-Object { $_ }
    $env:Path = ($pathEntries | Select-Object -Unique) -join [IO.Path]::PathSeparator
}

function Install-WinGetPackages([string[]] $packageIds, [hashtable] $versions, [switch] $skipInstall) {
    if ($skipInstall) {
        foreach ($packageId in $packageIds) { Write-Output "WinGetによる導入は -NoInstall によりスキップしました: $packageId" }
        return
    }
    foreach ($packageId in $packageIds) {
        if (Test-PackageAvailable $packageId) {
            Write-Output "既存の実行環境を使用: $packageId"
        }
        else {
            if (-not (Get-Command winget.exe -ErrorAction SilentlyContinue)) {
                throw "WinGetが見つかりません。必要なパッケージ $packageId を導入できません。App Installerを導入してから再実行してください。"
            }
            $arguments = @(
                'install', '--id', $packageId, '--exact', '--source', 'winget',
                '--accept-package-agreements', '--accept-source-agreements', '--disable-interactivity'
            )
            if ($versions.ContainsKey($packageId)) { $arguments += @('--version', $versions[$packageId]) }
            Invoke-NativeStep "WinGet: $packageId" 'winget.exe' $arguments
        }
    }
    Refresh-ProcessPath
}

function Test-PackageAvailable([string] $packageId) {
    switch ($packageId) {
        'Microsoft.PowerShell' { return $true }
        'Git.Git' { return [bool](Get-Command git.exe -ErrorAction SilentlyContinue) }
        'GitHub.cli' { return [bool](Get-Command gh.exe -ErrorAction SilentlyContinue) }
        'BurntSushi.ripgrep.MSVC' { return [bool](Get-Command rg.exe -ErrorAction SilentlyContinue) }
        'Microsoft.VisualStudioCode' { return [bool](Get-Command code.cmd -ErrorAction SilentlyContinue) }
        'Microsoft.DotNet.SDK.11' { return (Test-RepositoryDotNetSdk) }
        'RubyInstallerTeam.RubyWithDevKit.3.4' { return (Test-RubyVersion) }
        default { return $false }
    }
}

function Test-NodeVersion([string] $expectedVersion) {
    $node = Get-Command node.exe -ErrorAction SilentlyContinue
    if (-not $node) { return $false }
    $version = & $node.Source --version
    return ($LASTEXITCODE -eq 0 -and $version -eq "v$expectedVersion")
}

function Install-NodeJs([string] $installerUri) {
    $installerPath = Join-Path ([IO.Path]::GetTempPath()) "node-install-$([guid]::NewGuid()).msi"
    try {
        Write-Output "Node.js公式インストーラーを取得: $installerUri"
        Invoke-WebRequest -Uri $installerUri -OutFile $installerPath
        $signature = Get-AuthenticodeSignature -LiteralPath $installerPath
        if ($signature.Status -ne 'Valid' -or
            $signature.SignerCertificate.GetNameInfo([System.Security.Cryptography.X509Certificates.X509NameType]::SimpleName, $false) -ne 'OpenJS Foundation') {
            throw 'Node.js公式インストーラーの署名を確認できませんでした。'
        }
        $msiexec = Join-Path $env:SystemRoot 'System32/msiexec.exe'
        $arguments = @('/i', ('"' + $installerPath + '"'), '/passive', '/norestart')
        $installer = Start-Process -FilePath $msiexec -ArgumentList $arguments -Wait -PassThru
        switch ($installer.ExitCode) {
            0 { Write-Output 'Node.jsをインストールしました。' }
            3010 { Write-Output 'Node.jsをインストールしました。適用にはWindowsの再起動が必要です。' }
            default { throw "Node.jsのインストールが終了コード $($installer.ExitCode) で失敗しました。" }
        }
        Refresh-ProcessPath
    }
    finally {
        if (Test-Path -LiteralPath $installerPath) { Remove-Item -LiteralPath $installerPath -Force }
    }
}

function Test-RubyVersion {
    $ruby = Get-Command ruby.exe -ErrorAction SilentlyContinue
    if (-not $ruby) { return $false }
    $version = & $ruby.Source -EUTF-8:UTF-8 -e 'print RUBY_VERSION'
    return ($LASTEXITCODE -eq 0 -and $version -match '^3\.(\d+)\.' -and [int]$Matches[1] -ge 2)
}

function Test-RepositoryDotNetSdk {
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if (-not $dotnet) { return $false }
    Push-Location $repositoryRoot
    try {
        $version = (& $dotnet.Source --version 2>$null | Select-Object -Last 1)
        return ($LASTEXITCODE -eq 0 -and $version -match '^11\.0\.1\d\d$')
    }
    finally { Pop-Location }
}

function Install-VSCodeExtensions([string[]] $extensionIds, [switch] $skipInstall) {
    if ($skipInstall) {
        foreach ($extensionId in $extensionIds) { Write-Output "VS Code拡張の導入は -NoInstall によりスキップしました: $extensionId" }
        return
    }
    $code = Get-Command code.cmd -ErrorAction SilentlyContinue
    if (-not $code) { throw 'VS Codeのcodeコマンドが見つかりません。' }
    $installed = @(& $code.Source --list-extensions)
    if ($LASTEXITCODE -ne 0) { throw 'VS Code拡張の一覧を取得できませんでした。' }
    foreach ($extensionId in $extensionIds) {
        if ($installed -contains $extensionId) { Write-Output "既存VS Code拡張を使用: $extensionId" }
        else { Invoke-NativeStep "VS Code拡張: $extensionId" $code.Source @('--install-extension', $extensionId) }
    }
}

function Invoke-PowerShellTests($settings) {
    foreach ($relativePath in @($settings.PowerShellTests)) {
        $testPath = Join-Path $repositoryRoot $relativePath
        if (-not (Test-Path -LiteralPath $testPath -PathType Leaf)) {
            throw "PowerShellテストが見つかりません: $relativePath"
        }
        Invoke-NativeStep "PowerShellテスト: $relativePath" 'pwsh.exe' @('-NoProfile', '-File', $testPath)
    }
}

function Invoke-CSharpSetup($settings) {
    $configuration = $settings.CSharp
    $solutionPath = Join-Path $repositoryRoot $configuration.Solution
    if (-not (Test-Path -LiteralPath $solutionPath -PathType Leaf)) { throw "Solution が見つかりません: $($configuration.Solution)" }
    $dotnet = Get-Command dotnet.exe -ErrorAction SilentlyContinue
    if (-not $dotnet) { throw 'dotnet が見つかりません。SDKのインストール後にPowerShellを開き直してください。' }
    Push-Location $repositoryRoot
    try {
        if ($configuration.RestoreTools) { Invoke-NativeStep 'dotnet tool restore' $dotnet.Source @('tool', 'restore') }
        if ($configuration.Initialize -and (Test-Path -LiteralPath (Join-Path $repositoryRoot $configuration.Initialize) -PathType Leaf)) {
            Invoke-NativeStep 'C#初期化' 'pwsh.exe' @('-NoProfile', '-File', (Join-Path $repositoryRoot $configuration.Initialize))
        }
        elseif ($configuration.LocalDependency) {
            Invoke-LocalDependencyBuild ([string]$configuration.LocalDependency) $solutionPath
        }
        else {
            Invoke-NativeStep 'dotnet restore' $dotnet.Source @('restore', $solutionPath)
        }
        $buildArguments = @('build', $solutionPath, '--no-restore')
        if ($configuration.LocalDependency) { $buildArguments += @('--configuration', 'Release') }
        Invoke-NativeStep 'dotnet build' $dotnet.Source $buildArguments
        $testMode = if ($configuration.ContainsKey('TestMode')) { [string]$configuration.TestMode } else { 'Run' }
        switch ($testMode) {
            'Run' {
                $testArguments = @('test', '--solution', $solutionPath, '--no-build')
                if ($configuration.LocalDependency) { $testArguments += @('--configuration', 'Release') }
                if ($configuration.TestArgs) { $testArguments += @($configuration.TestArgs) }
                Invoke-NativeStep 'dotnet test' $dotnet.Source $testArguments
            }
            'List' {
                $testArguments = @('test', '--solution', $solutionPath, '--no-build', '--list-tests')
                if ($configuration.LocalDependency) { $testArguments += @('-c', 'Release') }
                if ($configuration.TestArgs) { $testArguments += @($configuration.TestArgs) }
                Invoke-NativeStep 'dotnet test list' $dotnet.Source $testArguments
            }
            'None' { }
            default { throw "CSharp.TestMode が無効です: $testMode" }
        }
    }
    finally { Pop-Location }
}

function Invoke-LocalDependencyBuild([string] $dependencyName, [string] $solutionPath) {
    $repository = Split-Path $solutionPath -Parent
    $dependencyRepository = Join-Path (Split-Path $repository -Parent) $dependencyName
    if (-not (Test-Path -LiteralPath $dependencyRepository -PathType Container)) {
        $origin = (& git.exe -C $repository remote get-url origin 2>$null | Select-Object -First 1)
        if ($LASTEXITCODE -eq 0 -and $origin -match 'github\.com[:/]([^/]+)/[^/]+?(?:\.git)?$') {
            $dependencyUrl = "https://github.com/$($Matches[1])/$dependencyName.git"
            Write-Output "開始: $dependencyName clone"
            & git.exe clone $dependencyUrl $dependencyRepository *> $null
            if ($LASTEXITCODE -ne 0) { throw "工程 '$dependencyName clone' が終了コード $LASTEXITCODE で失敗しました。" }
        }
        else {
            throw "ローカル依存 $dependencyName の取得先を導出できません。同じ親フォルダーに配置して再実行してください。"
        }
    }
    $feed = Join-Path (Split-Path $repository -Parent) 'marimo-packages'
    $dependencySolution = Join-Path $dependencyRepository 'ExpressionTreeParserCombinators.slnx'
    if (-not (Test-Path -LiteralPath $dependencySolution -PathType Leaf)) {
        throw "ローカル依存 $dependencyName の ExpressionTreeParserCombinators.slnx が見つかりません。"
    }
    New-Item -ItemType Directory -Path $feed -Force | Out-Null
    Invoke-NativeStep "$dependencyName Release build" 'dotnet.exe' @(
        'build', $dependencySolution, '-c', 'Release', "-p:PackageOutputPath=$feed"
    )
    Invoke-NativeStep "$dependencyName local feed restore" 'dotnet.exe' @(
        'restore', $solutionPath, "-p:RestoreAdditionalProjectSources=$feed"
    )
    Write-Output "ローカル依存 $dependencyName をReleaseビルドし、../marimo-packages から復元しました。"
}

function Invoke-TypeScriptSetup($settings, [string] $installerUri, [switch] $skipInstall) {
    $nodeVersion = [string] $settings.TypeScript.NodeVersion
    if (-not (Test-NodeVersion $nodeVersion)) {
        if (-not $skipInstall) { Install-NodeJs $installerUri }
        if (-not (Test-NodeVersion $nodeVersion)) {
            throw "Node.js $nodeVersion が有効ではありません。インストールの結果とPATHを確認してください。"
        }
    }
    $npm = Get-Command npm.cmd -ErrorAction SilentlyContinue
    if (-not $npm) { throw 'npm.cmd が見つかりません。Node.jsのインストール後にPATHを確認してください。' }
    Push-Location $repositoryRoot
    try {
        Invoke-NativeStep 'npm ci' $npm.Source @('ci')
        Invoke-NativeStep 'npm run lint' $npm.Source @('run', 'lint')
        Invoke-NativeStep 'npm run build' $npm.Source @('run', 'build')
        Invoke-NativeStep 'npm test' $npm.Source @('test')
    }
    finally { Pop-Location }
}

function Invoke-RubySetup($settings) {
    $directory = Join-Path $repositoryRoot ([string]$settings.Ruby.Directory)
    if (-not (Test-Path -LiteralPath $directory -PathType Container)) { throw "Rubyプロジェクトのフォルダーがありません: $($settings.Ruby.Directory)" }
    $ruby = Get-Command ruby.exe -ErrorAction SilentlyContinue
    if (-not $ruby) { throw 'Rubyが見つかりません。RubyInstallerの導入後にPATHを確認してください。' }
    Push-Location $directory
    try {
        $rubyVersion = (& $ruby.Source -EUTF-8:UTF-8 -e 'print RUBY_VERSION').Trim()
        if ($rubyVersion -notmatch '^3\.(\d+)\.' -or [int]$Matches[1] -lt 2) { throw "Ruby 3.2以降の3.xが必要です（現在: $rubyVersion）。" }
        Invoke-NativeStep 'bundle install' $ruby.Source @('-EUTF-8:UTF-8', '-S', 'bundle', 'install')
        Invoke-NativeStep 'bundle exec rspec' $ruby.Source @('-EUTF-8:UTF-8', '-S', 'bundle', 'exec', 'rspec')
    }
    finally { Pop-Location }
}

function Invoke-VisualStudioSetup($settings, [switch] $skipInstall) {
    $workload = [string]$settings.VisualStudio.Workload
    if (-not $workload) { throw 'VisualStudio.Workload にワークロードIDがありません。' }
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
    $instances = @()
    if (Test-Path -LiteralPath $vswhere -PathType Leaf) {
        $workloadInstances = @(& $vswhere -latest -products '*' -version '[18.12,)' -requires $workload -property installationPath)
        if ($LASTEXITCODE -eq 0 -and $workloadInstances.Count -gt 0) {
            Write-Output 'Visual Studio 18.12以降で必要なワークロードを確認しました。'
            return
        }
        $instanceJson = & $vswhere -latest -products '*' -version '[18.12,)' -format json
        if ($LASTEXITCODE -eq 0 -and $instanceJson) {
            $instances = @(($instanceJson -join [Environment]::NewLine) | ConvertFrom-Json)
        }
    }
    $allInstances = @()
    if (Test-Path -LiteralPath $vswhere -PathType Leaf) { $allInstances = @(& $vswhere -all -products '*' -property installationPath) }
    if ($instances.Count -gt 0) {
        $instance = $instances[0]
        if (-not $instance.installationPath -or -not $instance.channelId) {
            throw 'Visual Studio 18.12以降のインスタンス情報に installationPath または channelId がありません。Visual Studio Installerで確認してください。'
        }
        if ($skipInstall) { throw "Visual Studio 18.12以降にワークロード $workload がありません。-NoInstall のため既存インスタンスは変更しません。" }
        $setup = Join-Path (Split-Path $vswhere -Parent) 'setup.exe'
        if (-not (Test-Path -LiteralPath $setup -PathType Leaf)) {
            throw "Visual Studio Installer の setup.exe が見つかりません。Installerから既存インスタンスへ $workload を追加してください。"
        }
        $arguments = @(
            'modify', '--installPath', $instance.installationPath, '--channelId', $instance.channelId,
            '--add', $workload, '--includeRecommended', '--passive', '--norestart'
        )
        Write-Output "Visual Studioの既存インスタンスへワークロードを追加: $workload"
        & $setup @arguments
        $installerExitCode = $LASTEXITCODE
        if ($installerExitCode -eq 0) { Write-Output 'Visual Studioのワークロードを追加しました。'; return }
        if ($installerExitCode -eq 3010) { Write-Output 'Visual Studioのワークロードを追加しました。適用にはWindowsの再起動が必要です。'; return }
        throw "Visual Studioワークロード追加工程が終了コード $installerExitCode で失敗しました。"
    }
    if ($allInstances.Count -gt 0) {
        throw '18.12以降のVisual Studioがありません。既存インスタンスの入れ替えや旧版更新は行いません。Visual Studio Installerで対応する版を準備してください。'
    }
    if ($skipInstall) { throw '条件を満たすVisual Studioがありません。-NoInstall では導入できません。' }
    if (-not (Get-Command winget.exe -ErrorAction SilentlyContinue)) { throw 'WinGetが見つかりません。App Installerを導入してから再実行してください。' }
    Invoke-NativeStep 'Visual Studio Community' 'winget.exe' @(
        'install', '--id', 'Microsoft.VisualStudio.Community', '--exact', '--source', 'winget',
        '--override', "--wait --passive --add $workload --includeRecommended",
        '--accept-package-agreements', '--accept-source-agreements', '--disable-interactivity'
    )
    Refresh-ProcessPath
}

if ($env:OS -ne 'Windows_NT') { throw 'このセットアップはWindows専用です。' }
$settings = Get-ProjectSettings
$setupPlan = Get-SetupPlan $settings $Profile
if ($setupPlan.Steps -contains 'CSharp') {
    $solution = Join-Path $repositoryRoot $settings.CSharp.Solution
    if (-not (Test-Path -LiteralPath $solution -PathType Leaf)) { throw "CSharp.Solution が見つかりません: $($settings.CSharp.Solution)" }
}
if ($Plan) { $setupPlan; return }

if ($Profile -eq 'VisualStudio') {
    Invoke-VisualStudioSetup $settings -skipInstall:$NoInstall
}
else {
    $packageVersions = @{}
    if ($settings.CSharp -and $settings.CSharp.Solution) { $packageVersions['Microsoft.DotNet.SDK.11'] = '11.0.100' }
    Install-WinGetPackages $setupPlan.Packages $packageVersions -skipInstall:$NoInstall
    Install-VSCodeExtensions $setupPlan.Extensions -skipInstall:$NoInstall
    foreach ($step in $setupPlan.Steps) {
        switch ($step) {
            'PowerShellTests' { Invoke-PowerShellTests $settings }
            'CSharp' { Invoke-CSharpSetup $settings }
            'TypeScript' { Invoke-TypeScriptSetup $settings $setupPlan.NodeInstaller -skipInstall:$NoInstall }
            'Ruby' { Invoke-RubySetup $settings }
            default { throw "未対応のセットアップ工程です: $step" }
        }
    }
}

if (-not $NoEditor -and $Profile -ne 'VisualStudio') {
    if ($settings.Editor) {
        $editorTarget = Join-Path $repositoryRoot $settings.Editor
        if (-not (Test-Path -LiteralPath $editorTarget -PathType Leaf)) { throw "エディターで開くファイルがありません: $($settings.Editor)" }
    }
    else { $editorTarget = $repositoryRoot }
    Invoke-NativeStep 'エディターを開く' 'code.cmd' @($editorTarget)
}
