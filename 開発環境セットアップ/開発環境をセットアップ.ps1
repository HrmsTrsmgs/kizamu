#Requires -Version 7.0

<#
.SYNOPSIS
指定されたWindows開発プロファイルの準備とリポジトリの検証を実行します。Visual Studio専用以外のプロファイルでは、共通項目と選択した言語の工程、設定に応じてPowerShellのテストも実行します。
.PARAMETER Profile
Project.psd1で定義した標準工程または選択した言語・Visual Studioのプロファイル。省略時はStandard。
.PARAMETER Plan
実行する工程と導入項目だけを計画として出力し、導入・ビルド・検証・エディター起動を行いません。
.PARAMETER NoInstall
ツールや拡張機能の導入を省略します。依存関係の復元・ビルド・検証は計画に従って実行します。
.PARAMETER NoEditor
セットアップ終了後にVS Codeを起動しません。
.OUTPUTS
System.Object
Plan指定時は導入項目と工程の計画、通常実行時は進捗・検証結果。
.NOTES
Windows専用です。既存環境や対象プロジェクトの条件が合わない場合は例外を通知します。
#>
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

<#
.SYNOPSIS
このリポジトリに対応する開発環境設定を読み込みます。
.OUTPUTS
System.Collections.Hashtable
Project.psd1から読み込んだ設定。
.NOTES
設定ファイルがなければ処理を中断します。
#>
function Get-ProjectSettings {
    if (-not (Test-Path -LiteralPath $projectSettingsPath -PathType Leaf)) {
        throw 'このリポジトリ用の設定 Project.psd1 がありません。'
    }
    Import-PowerShellDataFile -LiteralPath $projectSettingsPath
}

<#
.SYNOPSIS
指定したプロファイルの導入・確認工程を、共通項目を重複させずに組み立てます。
.PARAMETER settings
Project.psd1の開発環境設定。
.PARAMETER selectedProfile
計画を作る対象プロファイル。
.OUTPUTS
System.Management.Automation.PSCustomObject
プロファイル名、パッケージ、拡張機能、確認工程と必要な場合のNode.jsインストーラーURI。
.NOTES
実際のインストールは行いません。必要な設定・OSアーキテクチャを検証します。
#>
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

<#
.SYNOPSIS
選択したプロファイルを実行できる設定があることを確認します。
.PARAMETER settings
検証するProject.psd1の設定。
.PARAMETER selectedProfile
個別の対象または標準工程のプロファイル名。
.NOTES
必須項目の欠落や定義されていない工程を例外として報告します。
#>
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

<#
.SYNOPSIS
C#用のSDK、VS Code拡張機能と検証工程を計画へ追加します。
.PARAMETER packages
パッケージIDを蓄積する変更可能なリスト。
.PARAMETER extensions
拡張機能IDを蓄積する変更可能なリスト。
.PARAMETER steps
検証工程を蓄積する変更可能なリスト。
.PARAMETER settings
共通のプロファイル設定。指定値によって追加項目は変わりません。
.NOTES
既に追加された項目を重複させません。
#>
function Add-CSharpPlan($packages, $extensions, $steps, $settings) {
    if (-not $packages.Contains('Microsoft.DotNet.SDK.11')) { $packages.Add('Microsoft.DotNet.SDK.11') }
    if (-not $extensions.Contains('ms-dotnettools.csdevkit')) { $extensions.Add('ms-dotnettools.csdevkit') }
    if (-not $steps.Contains('CSharp')) { $steps.Add('CSharp') }
}

<#
.SYNOPSIS
TypeScript用のVS Code拡張機能と検証工程を計画へ追加します。
.PARAMETER extensions
拡張機能IDを蓄積する変更可能なリスト。
.PARAMETER steps
検証工程を蓄積する変更可能なリスト。
.NOTES
既に追加された項目を重複させません。
#>
function Add-TypeScriptPlan($extensions, $steps) {
    if (-not $extensions.Contains('dbaeumer.vscode-eslint')) { $extensions.Add('dbaeumer.vscode-eslint') }
    if (-not $steps.Contains('TypeScript')) { $steps.Add('TypeScript') }
}

<#
.SYNOPSIS
Ruby用のパッケージと検証工程を計画へ追加します。
.PARAMETER packages
パッケージIDを蓄積する変更可能なリスト。
.PARAMETER steps
検証工程を蓄積する変更可能なリスト。
.NOTES
既に追加された項目を重複させません。
#>
function Add-RubyPlan($packages, $steps) {
    if (-not $packages.Contains('RubyInstallerTeam.RubyWithDevKit.3.4')) { $packages.Add('RubyInstallerTeam.RubyWithDevKit.3.4') }
    if (-not $steps.Contains('Ruby')) { $steps.Add('Ruby') }
}

<#
.SYNOPSIS
セットアップ内で一つの外部コマンドを実行し、異常終了を工程の失敗として扱います。
.PARAMETER stepName
進捗と失敗診断に表示する工程名。
.PARAMETER command
工程で起動する外部コマンドの名前またはパス。
.PARAMETER arguments
外部コマンドへ渡す引数を実行順に並べた配列。
.OUTPUTS
System.Object
工程名を含む進捗と外部コマンドの出力。
.NOTES
終了コードが0でなければ例外を通知します。
#>
function Invoke-NativeStep([string] $stepName, [string] $command, [string[]] $arguments) {
    Write-Output "開始: $stepName"
    & $command @arguments
    if ($LASTEXITCODE -ne 0) { throw "工程 '$stepName' が終了コード $LASTEXITCODE で失敗しました。" }
}

<#
.SYNOPSIS
現在のプロセスのPATHにユーザーとシステムの設定値を取り込みます。
.NOTES
現在のセッションで利用可能な項目を残しながら重複を除きます。ユーザー・システムの保存済み設定自体は変更しません。
#>
function Refresh-ProcessPath {
    $userPath = [Environment]::GetEnvironmentVariable('Path', 'User') -split [IO.Path]::PathSeparator
    $machinePath = [Environment]::GetEnvironmentVariable('Path', 'Machine') -split [IO.Path]::PathSeparator
    $pathEntries = @($env:Path -split [IO.Path]::PathSeparator) + @($machinePath) + @($userPath) | Where-Object { $_ }
    $env:Path = ($pathEntries | Select-Object -Unique) -join [IO.Path]::PathSeparator
}

<#
.SYNOPSIS
計画したパッケージのうち利用可能でないものをWinGetで導入します。
.PARAMETER packageIds
確認・導入するWinGetパッケージID。
.PARAMETER versions
版を固定するパッケージIDとその版の対応表。
.PARAMETER skipInstall
指定時は導入せず、スキップした項目を表示します。
.OUTPUTS
System.Object
既存ツールの利用、スキップまたは導入の進捗。
.NOTES
導入失敗時は例外を通知します。skipInstallを指定しない場合は処理後に現在のセッションのPATHを更新します。
#>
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

<#
.SYNOPSIS
WinGetパッケージに対応する既存の実行環境が利用可能か確認します。
.PARAMETER packageId
導入計画に含まれるWinGetパッケージID。
.OUTPUTS
System.Boolean
対応する実行環境が使える場合はtrue。SDKとRubyは必要な版の条件も確認し、未導入・未対応または版の条件を満たさない場合はfalse。
#>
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

<#
.SYNOPSIS
現在のPATHで使用するNode.jsが指定した版であるか確認します。
.PARAMETER expectedVersion
v接頭辞を付けない必要なNode.jsの版。
.OUTPUTS
System.Boolean
実行時の版が一致する場合はtrue。コマンドがないか失敗・不一致の場合はfalse。
#>
function Test-NodeVersion([string] $expectedVersion) {
    $node = Get-Command node.exe -ErrorAction SilentlyContinue
    if (-not $node) { return $false }
    $version = & $node.Source --version
    return ($LASTEXITCODE -eq 0 -and $version -eq "v$expectedVersion")
}

<#
.SYNOPSIS
指定したNode.jsのインストーラーを取得し、署名確認後に導入します。
.PARAMETER installerUri
必要版・アーキテクチャに対応するインストーラーの取得URI。
.OUTPUTS
System.Object
ダウンロードとセットアップの進捗。
.NOTES
署名または導入結果が正常でなければ例外を通知します。必要な再起動を案内し、導入成功時は現在のセッションのPATHを更新します。使用した一時インストーラーは削除します。
#>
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

<#
.SYNOPSIS
現在のPATHで使用するRubyが対応する版か確認します。
.OUTPUTS
System.Boolean
Rubyの版取得が正常終了し、3.2以降の3.xの場合はtrue。コマンドがないか版の取得に失敗、または版条件を満たさない場合はfalse。
#>
function Test-RubyVersion {
    $ruby = Get-Command ruby.exe -ErrorAction SilentlyContinue
    if (-not $ruby) { return $false }
    $version = & $ruby.Source -EUTF-8:UTF-8 -e 'print RUBY_VERSION'
    return ($LASTEXITCODE -eq 0 -and $version -match '^3\.(\d+)\.' -and [int]$Matches[1] -ge 2)
}

<#
.SYNOPSIS
リポジトリのSDK選択を使って必要な.NET SDKが利用可能か確認します。
.OUTPUTS
System.Boolean
リポジトリ内でのdotnetの版取得が正常終了し、11.0.1xxの場合はtrue。それ以外はfalse。
.NOTES
確認後も呼び出し元の作業場所は変わりません。
#>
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

<#
.SYNOPSIS
計画したVS Code拡張機能のうち未導入のものを追加します。
.PARAMETER extensionIds
確認・導入するVS Code拡張機能ID。
.PARAMETER skipInstall
指定時はVS Codeや拡張機能の状態を確認・変更せず、スキップを表示します。
.OUTPUTS
System.Object
既存拡張機能の利用、スキップまたは導入の進捗。
.NOTES
skipInstallを指定しない場合、VS Codeが利用できないか拡張機能の取得・導入が失敗した場合は中断します。
#>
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

<#
.SYNOPSIS
リポジトリ設定に記載したPowerShellテストを順番に実行します。
.PARAMETER settings
PowerShellTestsに相対パスでテストを指定した設定。
.OUTPUTS
System.Object
各テストの実行結果。
.NOTES
テストファイルの欠落またはいずれかの失敗で後続工程を止めます。
#>
function Invoke-PowerShellTests($settings) {
    foreach ($relativePath in @($settings.PowerShellTests)) {
        $testPath = Join-Path $repositoryRoot $relativePath
        if (-not (Test-Path -LiteralPath $testPath -PathType Leaf)) {
            throw "PowerShellテストが見つかりません: $relativePath"
        }
        Invoke-NativeStep "PowerShellテスト: $relativePath" 'pwsh.exe' @('-NoProfile', '-File', $testPath)
    }
}

<#
.SYNOPSIS
C#の依存関係を準備し、指定ソリューションをビルドして必要なテスト工程を実行します。
.PARAMETER settings
CSharpにソリューション、依存関係、テスト条件を指定した設定。
.OUTPUTS
System.Object
依存復元・初期化・ビルド・テストの各工程の出力。
.NOTES
設定に応じてテストの実行、一覧表示、省略を選びます。失敗を報告し、元の作業場所を復元します。
#>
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

<#
.SYNOPSIS
指定ソリューションが使うローカル開発依存のパッケージを準備し、そのソリューションを復元します。
.PARAMETER dependencyName
対象リポジトリの隣に配置する依存リポジトリ名。
.PARAMETER solutionPath
依存関係を復元するソリューションのパス。
.OUTPUTS
System.Object
ローカル依存の準備、Releaseビルド、復元の進捗。
.NOTES
依存リポジトリにはExpressionTreeParserCombinators.slnxが必要です。未配置なら対象リポジトリのGitHub originと同じ所有者の依存リポジトリを取得します。取得した依存リポジトリとこのリポジトリに隣接するmarimo-packagesローカルフィードは処理後も残ります。取得・ビルド・復元が失敗した場合は例外を通知します。
#>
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

<#
.SYNOPSIS
指定版Node.jsを準備し、npmの依存復元・Lint・ビルド・テストを行います。
.PARAMETER settings
TypeScriptに必要なNode.jsの版を指定した設定。
.PARAMETER installerUri
Node.jsが不足する場合に使用するインストーラーの取得URI。
.PARAMETER skipInstall
指定時はNode.jsの導入を省略し、版の一致を確認します。
.OUTPUTS
System.Object
ランタイム準備とnpmの各検証工程の出力。
.NOTES
必要版やnpmを使えない場合、または検証に失敗した場合は停止します。元の作業場所を復元します。
#>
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

<#
.SYNOPSIS
Rubyプロジェクトの依存復元とテストを実行します。
.PARAMETER settings
Rubyに対象ディレクトリを指定した設定。
.OUTPUTS
System.Object
依存復元とRSpecの実行結果。
.NOTES
対象ディレクトリと必要なRubyの版を確認し、失敗時は後続工程へ進みません。元の作業場所を復元します。
#>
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

<#
.SYNOPSIS
必要なVisual Studioの版とワークロードを確認し、不足する場合に準備します。
.PARAMETER settings
VisualStudioに必要なワークロードIDを指定した設定。
.PARAMETER skipInstall
指定時は導入・ワークロード追加を行わず、不足を例外として報告します。
.OUTPUTS
System.Object
既存環境の確認や導入の進捗。
.NOTES
既に対応版があれば必要なワークロードを確認・追加します。旧版しかない場合は置き換えず、必要な版の準備を案内します。
#>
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
