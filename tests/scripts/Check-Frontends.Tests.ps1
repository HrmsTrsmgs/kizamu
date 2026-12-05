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
    param(
        [hashtable]$Tested, [int[]]$ExpectedPorts, [int]$ExpectedStarts,
        [string[]]$ExpectedHealthUris, $ExpectedBuildCount, [string]$CaseName
    )

    if (($Tested.CheckedPorts -join ',') -ne ($ExpectedPorts -join ',')) { throw "$CaseName - ポート確認先が異なります。" }
    if ($Tested.Started.Count -ne $ExpectedStarts) { throw "$CaseName - 起動対象数が異なります。$($Tested.Failure)" }
    if (($Tested.HealthUris -join '|') -ne ($ExpectedHealthUris -join '|')) { throw "$CaseName - ヘルス確認先または順序が異なります。" }
    if ($null -ne $ExpectedBuildCount -and $Tested.Builds.Count -ne $ExpectedBuildCount) {
        throw "$CaseName - ビルド失敗後に処理を継続しました。"
    }
}

function Assert-TargetPathQueries {
    param([hashtable]$Tested, [string[]]$ExpectedProjects, [string]$CaseName)

    $expectedQueries = @(
        foreach ($project in $ExpectedProjects) {
            "msbuild $(Join-Path $Tested.Root $project) -nologo -getProperty:TargetPath"
        }
    )
    if (($Tested.TargetPathQueries -join '|') -ne ($expectedQueries -join '|')) {
        throw "$CaseName - 起動用DLLの取得先が異なります。期待: $($expectedQueries -join '|') 実際: $($Tested.TargetPathQueries -join '|') 失敗: $($Tested.Failure)"
    }
}

function Assert-StartupCleanup {
    param(
        [hashtable]$Tested, [int]$ExpectedChildren, [int[]]$ExpectedTreeStopIndices,
        [bool]$ExpectedLogsCreated, [string]$CaseName
    )

    if ($Tested.ChildIds.Count -ne $ExpectedChildren -or $Tested.Running) { throw "$CaseName - 起動した子プロセスの終了状態が異なります。" }
    $expectedTreeStops = @($ExpectedTreeStopIndices | ForEach-Object { $Tested.ChildIds[$_] })
    if (($Tested.TreeStops -join ',') -ne ($expectedTreeStops -join ',')) { throw "$CaseName - 子プロセスツリーの停止対象が異なります。" }
    if ($ExpectedLogsCreated) {
        if (-not $Tested.LogDirectory -or $Tested.LogsRemain) { throw "$CaseName - 一時ログが片付けられていません。" }
    } elseif ($Tested.LogDirectory -or $Tested.LogsRemain) { throw "$CaseName - 起動前に一時ログが作成されました。" }
}

function Assert-StartupCommands {
    param([hashtable]$Tested, [hashtable]$Expected, [string]$CaseName)

    if (($Tested.Builds -join '|') -ne ($Expected.Builds -join '|')) { throw "$CaseName - ビルド対象が異なります。" }
    for ($i = 0; $i -lt $Expected.Started.Count; $i++) {
        $actualStart = $Tested.Started[$i]
        $expectedStart = $Expected.Started[$i]
        if ($actualStart.Name -cne $expectedStart.Name -or $actualStart.File -ne $expectedStart.File -or
            $actualStart.Dir -ne $expectedStart.Dir -or $actualStart.Args -ne $expectedStart.Args) {
            throw "$CaseName - $($expectedStart.Name)の起動設定が異なります。"
        }
    }
}

function Get-ExpectedApiStart {
    param([string]$Root, [string]$Name)

    $directory = Join-Path $Root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
    $dll = Join-Path $directory 'custom output/Kizamu.Backend.AspNetCore.Api.dll'
    @{
        Name = $Name; File = 'dotnet'; Dir = $directory
        Args = ('"{0}" --urls http://localhost:5213 --environment Development' -f $dll)
    }
}

function Get-ExpectedReactStartup {
    param([string]$Root)

    $api = Get-ExpectedApiStart -Root $Root -Name 'API'
    $tsc = Join-Path $Root 'node_modules/typescript/bin/tsc'
    $domain = Join-Path $Root 'src/domains/typescript/tsconfig.json'
    $vite = Join-Path $Root 'node_modules/vite/bin/vite.js'
    @{
        Builds = @("dotnet build $($api.Dir) --nologo", "node $tsc --project $domain")
        Started = @(
            $api
            @{
                Name = 'React'; File = 'node'; Dir = Join-Path $Root 'src/frontends/typescript/react'
                Args = ('"{0}" --strictPort' -f $vite)
            }
        )
    }
}

function Get-ExpectedBlazorStartup {
    param([string]$Root)

    $api = Get-ExpectedApiStart -Root $Root -Name 'api'
    $directory = Join-Path $Root 'src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Server'
    $dll = Join-Path $directory 'custom output/Kizamu.Frontend.Blazor.Server.dll'
    @{
        Builds = @("dotnet build $($api.Dir) --nologo", "dotnet build $directory --nologo")
        Started = @(
            $api
            @{
                Name = 'frontend'; File = 'dotnet'; Dir = $directory
                Args = ('"{0}" --urls http://localhost:5214 --environment Development' -f $dll)
            }
        )
    }
}

function Assert-ExitDiagnostics {
    param([hashtable]$Tested, [hashtable]$Expected, [string]$CaseName)

    if ($Tested.ExitCode -ne $Expected.Code -or $Tested.ExitError -cne $Expected.Error) { throw "$CaseName - 代役の診断が異なります。" }
    foreach ($text in $Expected.Contains) {
        if ($Tested.Diagnostics -notlike "*$text*") { throw "$CaseName - 後始末前の診断に '$text' が表示されません。" }
    }
    foreach ($pattern in $Expected.Matches) {
        if ($Tested.Diagnostics -notmatch $pattern) { throw "$CaseName - 診断に '$pattern' が含まれません。" }
    }
    foreach ($text in $Expected.Excludes) {
        if ($Tested.Diagnostics -like "*$text*") { throw "$CaseName - 診断に '$text' が表示されました。" }
    }
}

function Assert-StartupOutcome {
    param([hashtable]$Tested, [string]$ExpectedFailure, [string]$ExpectedShownUri, [string]$CaseName)

    if ($Tested.ShownUri -ne $ExpectedShownUri -and ($Tested.ShownUri -or $ExpectedShownUri)) {
        throw "$CaseName - 開いた画面が異なります。"
    }
    if ($ExpectedFailure) {
        if (-not $Tested.Failure -or $Tested.Failure -notlike "*$ExpectedFailure*") {
            throw "$CaseName - 失敗の内容が異なります。"
        }
    } elseif ($Tested.Failure) {
        throw "$CaseName - 画面を確認できません。$($Tested.Failure)"
    }
}

$sourceScripts = Join-Path $PSScriptRoot '../../scripts'
$startupOutput = 'Startup output.'
$startupError = 'The frontend startup configuration is invalid.'
$exitCode = 37
$apiProject = 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
$blazorProject = 'src/frontends/dotnet/blazor/Kizamu.Frontend.Blazor.Server'
$frontends = @(
    @{
        Key = 'React'; Script = 'Check-React.ps1'; ApiName = 'API'; Name = 'React'; Port = 5173; File = 'node'; Directory = 'src/frontends/typescript/react'
        ExpectedStartup = ${function:Get-ExpectedReactStartup}
    },
    @{
        Key = 'Blazor'; Script = 'Check-Blazor.ps1'; ApiName = 'api'; Name = 'frontend'; Port = 5214; File = 'dotnet'; Directory = $blazorProject
        ExpectedStartup = ${function:Get-ExpectedBlazorStartup}
    }
)
# 終了時の標準出力・標準エラーを読むBlazorと、プロセス名・コード・標準エラーだけを読むReactを区別する。
$blazorExitDiagnostics = @{
    Code = $exitCode; Error = $startupError; Contains = @($startupError, $startupOutput)
    Matches = @(); Excludes = @()
}
$scenarios = @(
    @{
        Name = '正常に起動'; Kind = 'success'; Target = ''
        Starts = 2; ApiChecks = 1; FrontendChecks = 1; Children = 2; LogsCreated = $true; CheckStartupCommands = $true
        Expected = @{
            React = @{ Queries = @($apiProject); ShownUri = 'http://localhost:5173'; TreeStops = @(0, 1); Failure = $null }
            Blazor = @{ Queries = @($apiProject, $blazorProject); ShownUri = 'http://localhost:5214'; TreeStops = @(); Failure = $null }
        }
    },
    @{
        Name = '画面側が起動直後に終了'; Kind = 'exit'; Target = 'frontend'
        Starts = 2; ApiChecks = 1; FrontendChecks = 0; Children = 1; LogsCreated = $true
        Expected = @{
            React = @{
                Queries = @($apiProject); ShownUri = $null; TreeStops = @(0); Failure = 'React を起動できませんでした。'
                Diagnostics = @{ Code = $exitCode; Error = $startupError; Contains = @($startupError); Matches = @('\bReact\b', "\b$exitCode\b"); Excludes = @($startupOutput) }
            }
            Blazor = @{
                Queries = @($apiProject, $blazorProject); ShownUri = $null; TreeStops = @(); Failure = 'frontend を起動できませんでした。'
                Diagnostics = $blazorExitDiagnostics
            }
        }
    },
    @{
        Name = 'APIが起動直後に終了'; Kind = 'exit'; Target = 'api'
        Starts = 1; ApiChecks = 0; FrontendChecks = 0; Children = 0; LogsCreated = $true
        Expected = @{
            React = @{
                Queries = @($apiProject); ShownUri = $null; TreeStops = @(); Failure = 'API を起動できませんでした。'
                Diagnostics = @{ Code = $exitCode; Error = $startupError; Contains = @($startupError); Matches = @('\bAPI\b', "\b$exitCode\b"); Excludes = @($startupOutput) }
            }
            Blazor = @{
                Queries = @($apiProject, $blazorProject); ShownUri = $null; TreeStops = @(); Failure = 'api を起動できませんでした。'
                Diagnostics = $blazorExitDiagnostics
            }
        }
    },
    @{
        Name = '画面側のヘルス確認が失敗'; Kind = 'health'; Target = 'frontend'
        Starts = 2; ApiChecks = 1; FrontendChecks = 60; Children = 2; LogsCreated = $true
        Expected = @{
            React = @{ Queries = @($apiProject); ShownUri = $null; TreeStops = @(0, 1); Failure = 'React を起動できませんでした。' }
            Blazor = @{ Queries = @($apiProject, $blazorProject); ShownUri = $null; TreeStops = @(); Failure = 'frontend を起動できませんでした。' }
        }
    },
    @{
        Name = '画面側の起動時に例外'; Kind = 'start'; Target = 'frontend'
        Starts = 2; ApiChecks = 1; FrontendChecks = 0; Children = 1; LogsCreated = $true
        Expected = @{
            React = @{ Queries = @($apiProject); ShownUri = $null; TreeStops = @(0); Failure = $startupError }
            Blazor = @{ Queries = @($apiProject, $blazorProject); ShownUri = $null; TreeStops = @(); Failure = $startupError }
        }
    },
    @{
        Name = 'APIのビルドに失敗'; Kind = 'api-build'; Target = 'api'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 1; LogsCreated = $false
        Expected = @{
            React = @{ Queries = @(); ShownUri = $null; TreeStops = @(); Failure = '業務APIのビルドに失敗しました。' }
            Blazor = @{ Queries = @(); ShownUri = $null; TreeStops = @(); Failure = 'ビルドに失敗しました:' }
        }
    },
    @{
        Name = '画面または共有Domainのビルドに失敗'; Kind = 'frontend-build'; Target = 'frontend'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 2; LogsCreated = $false
        Expected = @{
            React = @{ Queries = @(); ShownUri = $null; TreeStops = @(); Failure = '共有Domainのビルドに失敗しました。' }
            Blazor = @{ Queries = @(); ShownUri = $null; TreeStops = @(); Failure = 'ビルドに失敗しました:' }
        }
    },
    @{
        Name = '起動用DLLの取得コマンドが失敗'; Kind = 'target-path-error'; Target = 'api'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 2; LogsCreated = $false
        Expected = @{
            React = @{ Queries = @($apiProject); ShownUri = $null; TreeStops = @(); Failure = '起動用DLLのパスを取得できませんでした。' }
            Blazor = @{ Queries = @($apiProject); ShownUri = $null; TreeStops = @(); Failure = '起動用DLLのパスを取得できませんでした。' }
        }
    },
    @{
        Name = '起動用DLLのパスが空'; Kind = 'target-path-empty'; Target = 'api'
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 2; LogsCreated = $false
        Expected = @{
            React = @{ Queries = @($apiProject); ShownUri = $null; TreeStops = @(); Failure = '起動用DLLのパスを取得できませんでした。' }
            Blazor = @{ Queries = @($apiProject); ShownUri = $null; TreeStops = @(); Failure = '起動用DLLのパスを取得できませんでした。' }
        }
    }
)
$reactPreflightScenarios = @(
    @{
        Name = 'Viteが未導入'; Kind = 'missing-vite'; Target = ''
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 0; LogsCreated = $false
        Expected = @{ React = @{ Queries = @(); ShownUri = $null; TreeStops = @(); Failure = 'npm依存関係が見つかりません。' } }
    },
    @{
        Name = 'TypeScriptが未導入'; Kind = 'missing-tsc'; Target = ''
        Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 0; LogsCreated = $false
        Expected = @{ React = @{ Queries = @(); ShownUri = $null; TreeStops = @(); Failure = 'npm依存関係が見つかりません。' } }
    }
)

foreach ($frontend in $frontends) {
    foreach ($scenario in ($scenarios + $reactPreflightScenarios)) {
        $expected = $scenario.Expected[$frontend.Key]
        if ($null -eq $expected) { continue }

        $tested = Invoke-CheckFixture -Frontend $frontend -Scenario $scenario
        $caseName = "$($frontend.Script): $($scenario.Name)"
        $expectedHealthUris = @('http://localhost:5213/api/health') * $scenario.ApiChecks +
            @("http://localhost:$($frontend.Port)/api/health") * $scenario.FrontendChecks

        Assert-StartupAttempts -Tested $tested -ExpectedPorts @(5213, $frontend.Port) -ExpectedStarts $scenario.Starts `
            -ExpectedHealthUris $expectedHealthUris -ExpectedBuildCount $scenario.Builds -CaseName $caseName
        Assert-TargetPathQueries -Tested $tested -ExpectedProjects $expected.Queries -CaseName $caseName
        Assert-StartupCleanup -Tested $tested -ExpectedChildren $scenario.Children -ExpectedTreeStopIndices $expected.TreeStops `
            -ExpectedLogsCreated $scenario.LogsCreated -CaseName $caseName
        Assert-StartupOutcome -Tested $tested -ExpectedFailure $expected.Failure -ExpectedShownUri $expected.ShownUri -CaseName $caseName
        if ($scenario.CheckStartupCommands) {
            Assert-StartupCommands -Tested $tested -Expected (& $frontend.ExpectedStartup $tested.Root) -CaseName $caseName
        }
        if ($expected.Diagnostics) {
            Assert-ExitDiagnostics -Tested $tested -Expected $expected.Diagnostics -CaseName $caseName
        }
        Write-Output "$caseName - 成功"
    }
}
