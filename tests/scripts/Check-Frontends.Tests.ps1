$ErrorActionPreference = 'Stop'

function Copy-FrontendCheckFixture {
    param([System.IO.DirectoryInfo]$Root, [hashtable]$Frontend, [hashtable]$Scenario)

    $scripts = $Root.CreateSubdirectory('scripts')
    Copy-Item (Join-Path $sourceScripts $Frontend.Script) $scripts.FullName
    @'
. (Join-Path $sourceScripts 'FrontendCheck.ps1')
function Assert-CheckPortsAvailable {
    param([int]$ApiPort, [int]$FrontendPort)
    $fixtureState.CheckedPorts = @($ApiPort, $FrontendPort)
}
function Show-FrontendForManualCheck {
    param([string]$Uri)
    $fixtureState.ShownUri = $Uri
}
'@ | Set-Content (Join-Path $scripts.FullName 'FrontendCheck.ps1')

    $Root.CreateSubdirectory('src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api') | Out-Null
    $Root.CreateSubdirectory($Frontend.Directory) | Out-Null
    if ($Frontend.File -eq 'node') {
        $vite = $Root.CreateSubdirectory('node_modules/vite/bin')
        $typescript = $Root.CreateSubdirectory('node_modules/typescript/bin')
        if ($Scenario.Kind -ne 'missing-vite') {
            New-Item -ItemType File -Path (Join-Path $vite.FullName 'vite.js') | Out-Null
        }
        if ($Scenario.Kind -ne 'missing-tsc') {
            New-Item -ItemType File -Path (Join-Path $typescript.FullName 'tsc') | Out-Null
        }
    }

    Join-Path $scripts.FullName $Frontend.Script
}

function dotnet {
    if ($args[0] -eq 'msbuild') {
        $fixtureState.TargetPathQueries.Add(($args -join ' '))
        & cmd.exe /d /c exit ([int]($kind -eq 'target-path-error'))
        if ($kind -eq 'target-path-error' -or $kind -eq 'target-path-empty') { return }
        Join-Path $args[1] "custom output/$(Split-Path $args[1] -Leaf).dll"
        return
    }

    $fixtureState.Builds.Add(('dotnet ' + ($args -join ' ')))
    $fail = ($kind -eq 'api-build' -and $fixtureState.Builds.Count -eq 1) -or
        ($kind -eq 'frontend-build' -and $fixtureState.Builds.Count -eq 2)
    & cmd.exe /d /c exit ([int]$fail)
}

function node {
    $fixtureState.Builds.Add(('node ' + ($args -join ' ')))
    & cmd.exe /d /c exit ([int]($kind -eq 'frontend-build'))
}

function Invoke-WebRequest {
    param([string]$Uri, [int]$TimeoutSec)

    $fixtureState.HealthUris.Add($Uri)
    if ($kind -eq 'health' -and $Uri -eq $frontendHealth) {
        @{ StatusCode = [int][System.Net.HttpStatusCode]::NoContent }
    } else {
        @{ StatusCode = [int][System.Net.HttpStatusCode]::OK }
    }
}

function Start-Sleep { param([int]$Milliseconds) }

function Start-Process {
    param(
        [string]$FilePath, [string]$ArgumentList, [string]$WorkingDirectory,
        [string]$RedirectStandardOutput, [string]$RedirectStandardError,
        [string]$WindowStyle, [switch]$PassThru
    )

    $fixtureState.CheckLogs = Split-Path $RedirectStandardError -Parent
    $name = [IO.Path]::GetFileNameWithoutExtension($RedirectStandardError)
    $fixtureState.Started.Add(@{ Name = $name; File = $FilePath; Args = $ArgumentList; Dir = $WorkingDirectory })
    if ($name -eq $failedServer -and $kind -eq 'start') { throw $startupError }

    $PSBoundParameters.FilePath = (Get-Process -Id $PID).Path
    if ($name -eq $failedServer -and $kind -eq 'exit') {
        $PSBoundParameters.ArgumentList = "-NoProfile -NonInteractive -Command `"[Console]::WriteLine('$startupOutput'); [Console]::Error.WriteLine('$startupError'); exit $exitCode`""
        $process = Microsoft.PowerShell.Management\Start-Process @PSBoundParameters -Wait
        $fixtureState.ExitCode = $process.ExitCode
        $fixtureState.ExitError = [IO.File]::ReadAllText($RedirectStandardError).TrimEnd()
    } else {
        $PSBoundParameters.ArgumentList = '-NoProfile -NonInteractive -Command "Start-Sleep -Seconds 120"'
        $process = Microsoft.PowerShell.Management\Start-Process @PSBoundParameters
        $fixtureState.Children.Add((Get-Process -Id $process.Id))
    }
    $process
}

function taskkill.exe {
    $target = $fixtureState.Children | Where-Object Id -eq ([int]$args[1])
    if (-not $target -or ($args -join ' ') -ne "/PID $($target.Id) /T /F") {
        throw '代役以外のプロセス停止、またはツリーを含まない停止が要求されました。'
    }
    $fixtureState.TreeStops.Add($target.Id)
    & (Join-Path $env:WINDIR 'System32/taskkill.exe') @args
}

function Invoke-CheckFixture {
    param([hashtable]$Frontend, [hashtable]$Scenario)

    $fixture = [IO.Directory]::CreateTempSubdirectory('kizamu-frontend-check-test-')
    $kind = $Scenario.Kind
    $failedServer = switch ($Scenario.Target) {
        'api' { $Frontend.ApiName }
        'frontend' { $Frontend.Name }
    }
    $frontendHealth = "http://localhost:$($Frontend.Port)/api/health"
    $fixtureState = New-FrontendCheckState

    try {
        $check = Copy-FrontendCheckFixture -Root $fixture -Frontend $Frontend -Scenario $Scenario
        $execution = Invoke-FrontendCheckScript -Check $check -FixtureState $fixtureState
        Get-FrontendCheckResult -Root $fixture -FixtureState $fixtureState -Execution $execution
    } finally {
        Remove-FrontendCheckFixture -Root $fixture -FixtureState $fixtureState
    }
}

function New-FrontendCheckState {
    @{
        CheckedPorts = @()
        Builds = [System.Collections.Generic.List[string]]::new()
        TargetPathQueries = [System.Collections.Generic.List[string]]::new()
        Started = [System.Collections.Generic.List[hashtable]]::new()
        HealthUris = [System.Collections.Generic.List[string]]::new()
        Children = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
        TreeStops = [System.Collections.Generic.List[int]]::new()
        ShownUri = $null
        CheckLogs = $null
        ExitCode = $null
        ExitError = $null
    }
}

function Invoke-FrontendCheckScript {
    param([string]$Check, [hashtable]$FixtureState)

    $diagnostics = [System.Collections.Generic.List[string]]::new()
    $failure = $null
    try {
        & $Check *>&1 | ForEach-Object {
            if ($FixtureState.CheckLogs -and (Test-Path -LiteralPath $FixtureState.CheckLogs) -and
                ($FixtureState.Children.Count -eq 0 -or -not $FixtureState.Children[0].HasExited)) {
                $diagnostics.Add([string]$_)
            }
        }
    } catch {
        $failure = $_.Exception.Message
    }

    @{
        Failure = $failure
        Diagnostics = $diagnostics -join [Environment]::NewLine
    }
}

function Get-FrontendCheckResult {
    param([System.IO.DirectoryInfo]$Root, [hashtable]$FixtureState, [hashtable]$Execution)

    @{
        Root = $Root.FullName
        CheckedPorts = $FixtureState.CheckedPorts
        Builds = $FixtureState.Builds
        TargetPathQueries = $FixtureState.TargetPathQueries
        Started = $FixtureState.Started
        HealthUris = $FixtureState.HealthUris
        ChildIds = @($FixtureState.Children | ForEach-Object Id)
        Running = @($FixtureState.Children | Where-Object { -not $_.HasExited }).Count
        TreeStops = $FixtureState.TreeStops
        ShownUri = $FixtureState.ShownUri
        LogDirectory = $FixtureState.CheckLogs
        LogsRemain = $FixtureState.CheckLogs -and (Test-Path -LiteralPath $FixtureState.CheckLogs)
        ExitCode = $FixtureState.ExitCode
        ExitError = $FixtureState.ExitError
        Failure = $Execution.Failure
        Diagnostics = $Execution.Diagnostics
    }
}

function Remove-FrontendCheckFixture {
    param([System.IO.DirectoryInfo]$Root, [hashtable]$FixtureState)

    foreach ($child in $FixtureState.Children) {
        if (-not $child.HasExited) { $child.Kill(); $child.WaitForExit() }
        $child.Dispose()
    }
    if ($FixtureState.CheckLogs -and (Test-Path -LiteralPath $FixtureState.CheckLogs)) {
        [IO.Directory]::Delete($FixtureState.CheckLogs, $true)
    }
    $Root.Delete($true)
}

function Assert-StartupAttempts {
    param([hashtable]$Tested, [hashtable]$Frontend, [hashtable]$Scenario, [string]$CaseName, [string]$FrontendUri)

    $expectedHealth = @('http://localhost:5213/api/health') * $Scenario.ApiChecks + @("$FrontendUri/api/health") * $Scenario.FrontendChecks
    if (($Tested.CheckedPorts -join ',') -ne "5213,$($Frontend.Port)") { throw "$CaseName - ポート確認先が異なります。" }
    if ($Tested.Started.Count -ne $Scenario.Starts) { throw "$CaseName - 起動対象数が異なります。$($Tested.Failure)" }
    if (($Tested.HealthUris -join '|') -ne ($expectedHealth -join '|')) { throw "$CaseName - ヘルス確認先または順序が異なります。" }
    if ($Scenario.ContainsKey('Builds') -and $Tested.Builds.Count -ne $Scenario.Builds) {
        throw "$CaseName - ビルド失敗後に処理を継続しました。"
    }
}

function Assert-TargetPathQueries {
    param([hashtable]$Tested, [hashtable]$Frontend, [hashtable]$Scenario, [string]$CaseName)

    $expected = @()
    if ($Scenario.Starts -gt 0 -or $Scenario.Kind -like 'target-path-*') {
        $apiDirectory = Join-Path $Tested.Root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
        $expected += "msbuild $apiDirectory -nologo -getProperty:TargetPath"
        if ($Frontend.File -eq 'dotnet' -and $Scenario.Starts -gt 0) {
            $frontendDirectory = Join-Path $Tested.Root $Frontend.Directory
            $expected += "msbuild $frontendDirectory -nologo -getProperty:TargetPath"
        }
    }
    if (($Tested.TargetPathQueries -join '|') -ne ($expected -join '|')) { throw "$CaseName - 起動用DLLの取得先が異なります。期待: $($expected -join '|') 実際: $($Tested.TargetPathQueries -join '|') 失敗: $($Tested.Failure)" }
}

function Assert-StartupCleanup {
    param([hashtable]$Tested, [hashtable]$Frontend, [hashtable]$Scenario, [string]$CaseName)

    if ($Tested.ChildIds.Count -ne $Scenario.Children -or $Tested.Running) { throw "$CaseName - 起動した子プロセスの終了状態が異なります。" }
    $expectedTreeStops = if ($Frontend.Tree) { $Tested.ChildIds } else { @() }
    if (($Tested.TreeStops -join ',') -ne ($expectedTreeStops -join ',')) { throw "$CaseName - 子プロセスツリーの停止対象が異なります。" }
    if ($Scenario.Starts -gt 0) {
        if (-not $Tested.LogDirectory -or $Tested.LogsRemain) { throw "$CaseName - 一時ログが片付けられていません。" }
    } elseif ($Tested.LogDirectory -or $Tested.LogsRemain) { throw "$CaseName - 起動前に一時ログが作成されました。" }
}

function Assert-StartupSucceeded {
    param([hashtable]$Tested, [hashtable]$Frontend, [string]$CaseName, [string]$FrontendUri)

    if ($Tested.Failure -or $Tested.ShownUri -ne $FrontendUri) { throw "$CaseName - 画面を確認できません。$($Tested.Failure)" }

    $apiDirectory = Join-Path $Tested.Root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
    $apiDll = Join-Path $apiDirectory 'custom output/Kizamu.Backend.AspNetCore.Api.dll'
    $apiArgs = "`"$apiDll`" --urls http://localhost:5213 --environment Development"
    $apiStart = $Tested.Started[0]
    if ($apiStart.Name -cne $Frontend.ApiName -or $apiStart.File -ne 'dotnet' -or $apiStart.Dir -ne $apiDirectory -or $apiStart.Args -ne $apiArgs) {
        throw "$CaseName - APIの起動設定が異なります。"
    }

    $frontendDirectory = Join-Path $Tested.Root $Frontend.Directory
    if ($Frontend.File -eq 'node') {
        $expectedBuilds = @("dotnet build $apiDirectory --nologo", "node $(Join-Path $Tested.Root 'node_modules/typescript/bin/tsc') --project $(Join-Path $Tested.Root 'src/domains/typescript/tsconfig.json')")
        $frontendArgs = "`"$(Join-Path $Tested.Root 'node_modules/vite/bin/vite.js')`" --strictPort"
    } else {
        $expectedBuilds = @("dotnet build $apiDirectory --nologo", "dotnet build $frontendDirectory --nologo")
        $frontendArgs = "`"$(Join-Path $frontendDirectory 'custom output/Kizamu.Frontend.Blazor.Server.dll')`" --urls $FrontendUri --environment Development"
    }
    if (($Tested.Builds -join '|') -ne ($expectedBuilds -join '|')) { throw "$CaseName - ビルド対象が異なります。" }
    $startedFrontend = $Tested.Started[1]
    if ($startedFrontend.Name -cne $Frontend.Name -or $startedFrontend.File -ne $Frontend.File -or $startedFrontend.Dir -ne $frontendDirectory -or $startedFrontend.Args -ne $frontendArgs) {
        throw "$CaseName - 画面側の起動設定が異なります。"
    }
}

function Assert-ExitDiagnostics {
    param([hashtable]$Tested, [hashtable]$Frontend, [string]$CaseName, [string]$FailedServer)

    if ($Tested.ExitCode -ne $exitCode -or $Tested.ExitError -cne $startupError) { throw "$CaseName - 代役の診断が異なります。" }
    if ($Tested.Diagnostics -notlike "*$startupError*") { throw "$CaseName - 後始末前に標準エラーが表示されません。" }
    if ($Frontend.Tree) {
        if ($Tested.Diagnostics -notmatch "\b$FailedServer\b" -or $Tested.Diagnostics -notmatch "\b$exitCode\b" -or $Tested.Diagnostics -like "*$startupOutput*") {
            throw "$CaseName - Reactの診断（プロセス名、終了コード、標準エラー）が維持されていません。"
        }
    } elseif ($Tested.Diagnostics -notlike "*$startupOutput*") { throw "$CaseName - Blazorの標準出力が表示されません。" }
}

function Assert-StartupFailed {
    param([hashtable]$Tested, [hashtable]$Frontend, [hashtable]$Scenario, [string]$CaseName)

    if (-not $Tested.Failure -or $Tested.ShownUri) { throw "$CaseName - 起動失敗が伝わらないか画面を開こうとしました。" }
    $failedServer = if ($Scenario.Target -eq 'api') { $Frontend.ApiName } else { $Frontend.Name }
    $failureMessage = if ($Frontend.File -eq 'node' -and $Scenario.ContainsKey('ReactFailure')) { $Scenario.ReactFailure } else { $Scenario.Failure }
    $expectedFailure = $failureMessage -f $failedServer
    if ($Tested.Failure -notlike "*$expectedFailure*") { throw "$CaseName - 失敗の内容が異なります。" }

    if ($Scenario.Kind -eq 'exit') {
        Assert-ExitDiagnostics -Tested $Tested -Frontend $Frontend -CaseName $CaseName -FailedServer $failedServer
    }
}

$sourceScripts = Join-Path $PSScriptRoot '../../scripts'
$startupOutput = 'Startup output.'
$startupError = 'The frontend startup configuration is invalid.'
$exitCode = 37
$frontends = @(
    @{ Script = 'Check-React.ps1'; ApiName = 'API'; Name = 'React'; Port = 5173; File = 'node'; Directory = 'src/frontends/react'; Tree = $true },
    @{ Script = 'Check-Blazor.ps1'; ApiName = 'api'; Name = 'frontend'; Port = 5214; File = 'dotnet'; Directory = 'src/frontends/blazor/Kizamu.Frontend.Blazor.Server'; Tree = $false }
)
$scenarios = @(
    @{
        Name = '正常に起動'; Kind = 'success'; Target = ''
        Starts = 2; ApiChecks = 1; FrontendChecks = 1; Children = 2
    },
    @{
        Name = '画面側が起動直後に終了'; Kind = 'exit'; Target = 'frontend'
        Failure = '{0} を起動できませんでした。'
        Starts = 2; ApiChecks = 1; FrontendChecks = 0; Children = 1
    },
    @{
        Name = 'APIが起動直後に終了'; Kind = 'exit'; Target = 'api'
        Failure = '{0} を起動できませんでした。'
        Starts = 1; ApiChecks = 0; FrontendChecks = 0; Children = 0
    },
    @{
        Name = '画面側のヘルス確認が失敗'; Kind = 'health'; Target = 'frontend'
        Failure = '{0} を起動できませんでした。'
        Starts = 2; ApiChecks = 1; FrontendChecks = 60; Children = 2
    },
    @{
        Name = '画面側の起動時に例外'; Kind = 'start'; Target = 'frontend'
        Failure = $startupError
        Starts = 2; ApiChecks = 1; FrontendChecks = 0; Children = 1
    },
    @{
        Name = 'APIのビルドに失敗'; Kind = 'api-build'; Target = 'api'
        Failure = 'ビルドに失敗しました:'; ReactFailure = '業務APIのビルドに失敗しました。'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 1
    },
    @{
        Name = '画面または共有Domainのビルドに失敗'; Kind = 'frontend-build'; Target = 'frontend'
        Failure = 'ビルドに失敗しました:'; ReactFailure = '共有Domainのビルドに失敗しました。'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 2
    },
    @{
        Name = '起動用DLLの取得コマンドが失敗'; Kind = 'target-path-error'; Target = 'api'
        Failure = '起動用DLLのパスを取得できませんでした。'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 2
    },
    @{
        Name = '起動用DLLのパスが空'; Kind = 'target-path-empty'; Target = 'api'
        Failure = '起動用DLLのパスを取得できませんでした。'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 2
    }
)
$reactPreflightScenarios = @(
    @{
        Name = 'Viteが未導入'; Kind = 'missing-vite'; Target = ''
        Failure = 'npm依存関係が見つかりません。'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 0
    },
    @{
        Name = 'TypeScriptが未導入'; Kind = 'missing-tsc'; Target = ''
        Failure = 'npm依存関係が見つかりません。'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 0
    }
)

foreach ($frontend in $frontends) {
    $cases = if ($frontend.File -eq 'node') { $scenarios + $reactPreflightScenarios } else { $scenarios }
    foreach ($scenario in $cases) {
        $tested = Invoke-CheckFixture -Frontend $frontend -Scenario $scenario
        $caseName = "$($frontend.Script): $($scenario.Name)"
        $frontendUri = "http://localhost:$($frontend.Port)"

        Assert-StartupAttempts -Tested $tested -Frontend $frontend -Scenario $scenario -CaseName $caseName -FrontendUri $frontendUri
        Assert-TargetPathQueries -Tested $tested -Frontend $frontend -Scenario $scenario -CaseName $caseName
        Assert-StartupCleanup -Tested $tested -Frontend $frontend -Scenario $scenario -CaseName $caseName
        if ($scenario.Kind -eq 'success') {
            Assert-StartupSucceeded -Tested $tested -Frontend $frontend -CaseName $caseName -FrontendUri $frontendUri
        } else {
            Assert-StartupFailed -Tested $tested -Frontend $frontend -Scenario $scenario -CaseName $caseName
        }
        Write-Output "$caseName - 成功"
    }
}
