$ErrorActionPreference = 'Stop'

function Copy-FrontendCheckFixture {
    param([System.IO.DirectoryInfo]$Root, [hashtable]$Frontend)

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
        if ($kind -ne 'missing-vite') {
            New-Item -ItemType File -Path (Join-Path $vite.FullName 'vite.js') | Out-Null
        }
        if ($kind -ne 'missing-tsc') {
            New-Item -ItemType File -Path (Join-Path $typescript.FullName 'tsc') | Out-Null
        }
    }

    Join-Path $scripts.FullName $Frontend.Script
}

function dotnet {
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
    param([string]$Uri, [switch]$UseBasicParsing, [int]$TimeoutSec)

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
    $fixtureState = @{
        CheckedPorts = @()
        Builds = [System.Collections.Generic.List[string]]::new()
        Started = [System.Collections.Generic.List[hashtable]]::new()
        HealthUris = [System.Collections.Generic.List[string]]::new()
        Children = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
        TreeStops = [System.Collections.Generic.List[int]]::new()
        ShownUri = $null
        CheckLogs = $null
        ExitCode = $null
        ExitError = $null
    }
    $diagnostics = [System.Collections.Generic.List[string]]::new()
    try {
        $check = Copy-FrontendCheckFixture -Root $fixture -Frontend $Frontend
        $failure = $null
        try {
            & $check *>&1 | ForEach-Object {
                if ($fixtureState.CheckLogs -and (Test-Path -LiteralPath $fixtureState.CheckLogs) -and
                    ($fixtureState.Children.Count -eq 0 -or -not $fixtureState.Children[0].HasExited)) {
                    $diagnostics.Add([string]$_)
                }
            }
        } catch {
            $failure = $_.Exception.Message
        }

        @{
            Root = $fixture.FullName
            CheckedPorts = $fixtureState.CheckedPorts
            Builds = $fixtureState.Builds
            Started = $fixtureState.Started
            HealthUris = $fixtureState.HealthUris
            ChildIds = @($fixtureState.Children | ForEach-Object Id)
            Running = @($fixtureState.Children | Where-Object { -not $_.HasExited }).Count
            TreeStops = $fixtureState.TreeStops
            ShownUri = $fixtureState.ShownUri
            LogDirectory = $fixtureState.CheckLogs
            LogsRemain = $fixtureState.CheckLogs -and (Test-Path -LiteralPath $fixtureState.CheckLogs)
            ExitCode = $fixtureState.ExitCode
            ExitError = $fixtureState.ExitError
            Failure = $failure
            Diagnostics = $diagnostics -join [Environment]::NewLine
        }
    } finally {
        foreach ($child in $fixtureState.Children) {
            if (-not $child.HasExited) { $child.Kill(); $child.WaitForExit() }
            $child.Dispose()
        }
        if ($fixtureState.CheckLogs -and (Test-Path -LiteralPath $fixtureState.CheckLogs)) {
            [IO.Directory]::Delete($fixtureState.CheckLogs, $true)
        }
        $fixture.Delete($true)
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
    @{ Name = '正常に起動'; Kind = 'success'; Target = ''; Starts = 2; ApiChecks = 1; FrontendChecks = 1; Children = 2 },
    @{ Name = '画面側が起動直後に終了'; Kind = 'exit'; Target = 'frontend'; Starts = 2; ApiChecks = 1; FrontendChecks = 0; Children = 1 },
    @{ Name = 'APIが起動直後に終了'; Kind = 'exit'; Target = 'api'; Starts = 1; ApiChecks = 0; FrontendChecks = 0; Children = 0 },
    @{ Name = '画面側のヘルス確認が失敗'; Kind = 'health'; Target = 'frontend'; Starts = 2; ApiChecks = 1; FrontendChecks = 60; Children = 2 },
    @{ Name = '画面側の起動時に例外'; Kind = 'start'; Target = 'frontend'; Starts = 2; ApiChecks = 1; FrontendChecks = 0; Children = 1 },
    @{ Name = 'APIのビルドに失敗'; Kind = 'api-build'; Target = 'api'; Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 1 },
    @{ Name = '画面または共有Domainのビルドに失敗'; Kind = 'frontend-build'; Target = 'frontend'; Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 2 }
)
$reactPreflightScenarios = @(
    @{ Name = 'Viteが未導入'; Kind = 'missing-vite'; Target = ''; Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 0 },
    @{ Name = 'TypeScriptが未導入'; Kind = 'missing-tsc'; Target = ''; Starts = 0; ApiChecks = 0; FrontendChecks = 0; Children = 0; Builds = 0 }
)

foreach ($frontend in $frontends) {
    $cases = if ($frontend.File -eq 'node') { $scenarios + $reactPreflightScenarios } else { $scenarios }
    foreach ($scenario in $cases) {
        $tested = Invoke-CheckFixture -Frontend $frontend -Scenario $scenario
        $caseName = "$($frontend.Script): $($scenario.Name)"
        $frontendUri = "http://localhost:$($frontend.Port)"
        $expectedHealth = @('http://localhost:5213/api/health') * $scenario.ApiChecks + @("$frontendUri/api/health") * $scenario.FrontendChecks

        if (($tested.CheckedPorts -join ',') -ne "5213,$($frontend.Port)") { throw "$caseName - ポート確認先が異なります。" }
        if ($tested.Started.Count -ne $scenario.Starts) { throw "$caseName - 起動対象数が異なります。$($tested.Failure)" }
        if (($tested.HealthUris -join '|') -ne ($expectedHealth -join '|')) { throw "$caseName - ヘルス確認先または順序が異なります。" }
        if ($tested.ChildIds.Count -ne $scenario.Children -or $tested.Running) { throw "$caseName - 起動した子プロセスの終了状態が異なります。" }
        $expectedTreeStops = if ($frontend.Tree) { $tested.ChildIds } else { @() }
        if (($tested.TreeStops -join ',') -ne ($expectedTreeStops -join ',')) { throw "$caseName - 子プロセスツリーの停止対象が異なります。" }
        if ($scenario.Starts -gt 0) {
            if (-not $tested.LogDirectory -or $tested.LogsRemain) { throw "$caseName - 一時ログが片付けられていません。" }
        } elseif ($tested.LogDirectory -or $tested.LogsRemain) { throw "$caseName - 起動前に一時ログが作成されました。" }
        if ($scenario.ContainsKey('Builds') -and $tested.Builds.Count -ne $scenario.Builds) {
            throw "$caseName - ビルド失敗後に処理を継続しました。"
        }

        if ($scenario.Kind -eq 'success') {
            if ($tested.Failure -or $tested.ShownUri -ne $frontendUri) { throw "$caseName - 画面を確認できません。$($tested.Failure)" }
            $apiDirectory = Join-Path $tested.Root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
            $apiDll = Join-Path $apiDirectory 'bin/Debug/net11.0/Kizamu.Backend.AspNetCore.Api.dll'
            $apiArgs = "`"$apiDll`" --urls http://localhost:5213 --environment Development"
            $apiStart = $tested.Started[0]
            if ($apiStart.Name -cne $frontend.ApiName -or $apiStart.File -ne 'dotnet' -or $apiStart.Dir -ne $apiDirectory -or $apiStart.Args -ne $apiArgs) {
                throw "$caseName - APIの起動設定が異なります。"
            }
            $frontendDirectory = Join-Path $tested.Root $frontend.Directory
            if ($frontend.File -eq 'node') {
                $expectedBuilds = @("dotnet build $apiDirectory --nologo", "node $(Join-Path $tested.Root 'node_modules/typescript/bin/tsc') --project $(Join-Path $tested.Root 'src/domains/typescript/tsconfig.json')")
                $frontendArgs = "`"$(Join-Path $tested.Root 'node_modules/vite/bin/vite.js')`" --strictPort"
            } else {
                $expectedBuilds = @("dotnet build $apiDirectory --nologo", "dotnet build $frontendDirectory --nologo")
                $frontendArgs = "`"$(Join-Path $frontendDirectory 'bin/Debug/net11.0/Kizamu.Frontend.Blazor.Server.dll')`" --urls $frontendUri --environment Development"
            }
            if (($tested.Builds -join '|') -ne ($expectedBuilds -join '|')) { throw "$caseName - ビルド対象が異なります。" }
            $startedFrontend = $tested.Started[1]
            if ($startedFrontend.Name -cne $frontend.Name -or $startedFrontend.File -ne $frontend.File -or $startedFrontend.Dir -ne $frontendDirectory -or $startedFrontend.Args -ne $frontendArgs) {
                throw "$caseName - 画面側の起動設定が異なります。"
            }
        } else {
            if (-not $tested.Failure -or $tested.ShownUri) { throw "$caseName - 起動失敗が伝わらないか画面を開こうとしました。" }
            $failedServer = if ($scenario.Target -eq 'api') { $frontend.ApiName } else { $frontend.Name }
            $expectedFailure = switch ($scenario.Kind) {
                'start' { $startupError }
                'missing-vite' { 'npm依存関係が見つかりません。' }
                'missing-tsc' { 'npm依存関係が見つかりません。' }
                'api-build' { if ($frontend.Tree) { '業務APIのビルドに失敗しました。' } else { 'ビルドに失敗しました:' } }
                'frontend-build' { if ($frontend.Tree) { '共有Domainのビルドに失敗しました。' } else { 'ビルドに失敗しました:' } }
                default { "$failedServer を起動できませんでした。" }
            }
            if ($tested.Failure -notlike "*$expectedFailure*") { throw "$caseName - 失敗の内容が異なります。" }
            if ($scenario.Kind -eq 'exit') {
                if ($tested.ExitCode -ne $exitCode -or $tested.ExitError -cne $startupError) { throw "$caseName - 代役の診断が異なります。" }
                if ($tested.Diagnostics -notlike "*$startupError*") { throw "$caseName - 後始末前に標準エラーが表示されません。" }
                if ($frontend.Tree) {
                    if ($tested.Diagnostics -notmatch "\b$failedServer\b" -or $tested.Diagnostics -notmatch "\b$exitCode\b" -or $tested.Diagnostics -like "*$startupOutput*") {
                        throw "$caseName - Reactの診断（プロセス名、終了コード、標準エラー）が維持されていません。"
                    }
                } elseif ($tested.Diagnostics -notlike "*$startupOutput*") { throw "$caseName - Blazorの標準出力が表示されません。" }
            }
        }
        Write-Output "$caseName - 成功"
    }
}
