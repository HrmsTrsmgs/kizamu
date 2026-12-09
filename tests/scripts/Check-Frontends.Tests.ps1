$ErrorActionPreference = 'Stop'

<#
.SYNOPSIS
手動確認スクリプトを検証するための、ケース専用の一時環境を用意します。
.PARAMETER Root
このケース専用に作成した一時ディレクトリ。
.PARAMETER Frontend
確認するフロントエンドの起動条件と必要なファイルの設定。
.PARAMETER Scenario
依存関係などを失敗条件に応じて用意するシナリオ。
.OUTPUTS
System.String
テスト環境へ複製した手動確認スクリプトのパス。
.NOTES
ポート確認・画面表示の要求は記録されますが、実際の操作は行いません。
#>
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

<#
.SYNOPSIS
実際のビルドやMSBuildの照会を行わず、要求された操作を記録するdotnetの代役です。
.OUTPUTS
System.String
起動用DLLの照会ではテスト用のパスを返し、失敗・空のケースでは出力しません。
.NOTES
ビルドや起動用DLLの照会について、シナリオで指定した終了コードを再現します。
#>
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

<#
.SYNOPSIS
要求されたビルドコマンドを記録し、シナリオで指定した終了コードを再現するNode.jsの代役です。
.NOTES
実際のNode.jsは起動せず、フロントエンドのビルド失敗を再現できます。
#>
function node {
    $fixtureState.Builds.Add(('node ' + ($args -join ' ')))
    & cmd.exe /d /c exit ([int]($kind -eq 'frontend-build'))
}

<#
.SYNOPSIS
ヘルス確認先を記録し、シナリオに応じたHTTP応答を返す代役です。
.PARAMETER Uri
サーバーのヘルス確認先URL。
.PARAMETER TimeoutSec
元のコマンドのタイムアウト秒数。ここでは実通信を行わないため使用しません。
.OUTPUTS
System.Collections.Hashtable
観測するHTTP状態コード。
#>
function Invoke-WebRequest {
    param([string]$Uri, [int]$TimeoutSec)

    $fixtureState.HealthUris.Add($Uri)
    if ($kind -eq 'health' -and $Uri -eq $frontendHealth) {
        @{ StatusCode = [int][System.Net.HttpStatusCode]::NoContent }
    } else {
        @{ StatusCode = [int][System.Net.HttpStatusCode]::OK }
    }
}

<#
.SYNOPSIS
ヘルス確認の再試行で実時間の待機を行わない代役です。
.PARAMETER Milliseconds
元の待機コマンドへ渡された時間（ミリ秒）。
#>
function Start-Sleep { param([int]$Milliseconds) }

<#
.SYNOPSIS
指定された起動条件を記録し、テスト専用のPowerShell子プロセスで指定された起動・終了の状態を再現します。
.PARAMETER FilePath
検証対象のスクリプトが起動要求した実行ファイル。
.PARAMETER ArgumentList
検証対象が渡した起動引数。
.PARAMETER WorkingDirectory
起動時の作業ディレクトリ。
.PARAMETER RedirectStandardOutput
子プロセスの標準出力を書き込むログパス。
.PARAMETER RedirectStandardError
標準エラーのログパス。ファイル名から起動対象を識別します。
.PARAMETER WindowStyle
維持するプロセスの表示方式。
.PARAMETER PassThru
子プロセスの監視用オブジェクトを返す指定。
.OUTPUTS
System.Diagnostics.Process
代役として起動したPowerShellのプロセス。
.NOTES
起動例外・即時終了のケースを再現します。片付けの観測対象となるのは起動中のテスト用子プロセスだけです。
#>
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

<#
.SYNOPSIS
停止要求がテスト専用の子プロセスツリーに限定されているか確認する代役です。
.OUTPUTS
System.Object
確認後に実行したプロセス停止コマンドの出力。
.NOTES
テストで起動したプロセス以外、またはツリー全体の停止でない要求は、対象を停止せず例外とします。
#>
function taskkill.exe {
    $target = $fixtureState.Children | Where-Object Id -eq ([int]$args[1])
    if (-not $target -or ($args -join ' ') -ne "/PID $($target.Id) /T /F") {
        throw '代役以外のプロセス停止、またはツリーを含まない停止が要求されました。'
    }
    $fixtureState.TreeStops.Add($target.Id)
    & (Join-Path $env:WINDIR 'System32/taskkill.exe') @args
}

<#
.SYNOPSIS
一時環境で一つの手動確認ケースを実行し、起動・失敗・片付け状態を観測します。
.PARAMETER Frontend
ReactまたはBlazorの手動確認に関する設定。
.PARAMETER Scenario
検証する正常・異常条件。
.OUTPUTS
System.Collections.Hashtable
手動確認スクリプトの検証に必要な観測結果。
.NOTES
ポート確認、ビルド、HTTP応答、ブラウザー表示などは代役に置き換え、サーバーの代わりにテスト専用の子プロセスを実際に起動します。成否にかかわらずテスト用の子プロセスと一時領域を片付けます。
#>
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

<#
.SYNOPSIS
手動確認の呼び出し順序、診断、資源管理を観測する独立した状態を作ります。
.OUTPUTS
System.Collections.Hashtable
ポート照会・ビルド・起動・HTTP要求・子プロセス・画面表示等の空の履歴と観測領域。
#>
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

<#
.SYNOPSIS
確認スクリプトの失敗と片付け前に表示された診断を観測します。
.PARAMETER Check
一時テスト環境に複製した確認スクリプトのパス。
.PARAMETER FixtureState
このケースで利用する起動やログの観測領域。
.OUTPUTS
System.Collections.Hashtable
実行で受け取った失敗メッセージと、片付け前の診断。
#>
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

<#
.SYNOPSIS
片付けが期待どおりか検証できるよう、確認スクリプトの実行直後の状態を集めます。
.PARAMETER Root
ケース専用のリポジトリ代役のディレクトリ。
.PARAMETER FixtureState
実行中に記録した起動・ログ・HTTP要求等の情報。
.PARAMETER Execution
Invoke-FrontendCheckScriptが返した実行結果。
.OUTPUTS
System.Collections.Hashtable
照合用の実行履歴、プロセス・ログの残存状況と失敗・診断内容。
#>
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

<#
.SYNOPSIS
ケース専用の子プロセスと一時ファイル・ディレクトリを片付けます。
.PARAMETER Root
このケース専用の作業ディレクトリ。
.PARAMETER FixtureState
今回起動した子プロセスとログの観測領域。
.NOTES
まだ動作中の子プロセスを停止してハンドルを解放し、残った一時ログと作業ディレクトリを削除します。
#>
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

<#
.SYNOPSIS
ポート番号とヘルス確認先の順序、プロセス起動回数、および指定された場合のビルド回数を照合します。
.PARAMETER Tested
Invoke-CheckFixtureが返した観測結果。
.PARAMETER ExpectedPorts
事前に空きを確認するポート番号の期待順序。
.PARAMETER ExpectedStarts
実行中に要求するサーバー起動回数。
.PARAMETER ExpectedHealthUris
期待するヘルス確認URLの順序付き配列。
.PARAMETER ExpectedBuildCount
期待するビルド回数。nullの場合はこの回数を照合しません。
.PARAMETER CaseName
失敗したシナリオを特定するための表示名。
.NOTES
指定された回数やポート・ヘルス確認先の不一致を例外として報告します。ビルド・起動コマンドの内容はこの検証の対象外です。
#>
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

<#
.SYNOPSIS
起動用DLLのパスを取得したプロジェクトとMSBuildの引数を期待順に照合します。
.PARAMETER Tested
Invoke-CheckFixtureが返した観測結果。
.PARAMETER ExpectedProjects
照会するプロジェクトのテストルートからの相対パスの配列。
.PARAMETER CaseName
失敗したシナリオを特定するための表示名。
.NOTES
照会先や順序が異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
起動した子プロセスと一時ログの片付けを確認します。
.PARAMETER Tested
Invoke-CheckFixtureが返した観測結果。
.PARAMETER ExpectedChildren
テスト中に作成した子プロセス数の期待値。
.PARAMETER ExpectedTreeStopIndices
プロセスツリーごと停止する子プロセスの起動順の添字。
.PARAMETER ExpectedLogsCreated
一時ログ領域が作られるケースならtrue。
.PARAMETER CaseName
失敗したシナリオを特定するための表示名。
.NOTES
まだ動作している子プロセスや残存ログ、期待しない停止要求・ログ生成を例外とします。
#>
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

<#
.SYNOPSIS
ビルド対象と各プロセスの起動条件が期待どおりであることを確認します。
.PARAMETER Tested
Invoke-CheckFixtureが返した観測結果。
.PARAMETER Expected
期待するビルドコマンドと起動設定を保持する表。
.PARAMETER CaseName
失敗したシナリオを特定するための表示名。
.NOTES
ビルド・起動引数・実行場所が期待と異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
テスト用API起動コマンドの期待値を作ります。
.PARAMETER Root
テスト用リポジトリのルートディレクトリ。
.PARAMETER Name
起動対象の識別に期待するAPIの名前。
.OUTPUTS
System.Collections.Hashtable
APIの名前、実行ファイル、作業ディレクトリと起動引数。
#>
function Get-ExpectedApiStart {
    param([string]$Root, [string]$Name)

    $directory = Join-Path $Root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
    $dll = Join-Path $directory 'custom output/Kizamu.Backend.AspNetCore.Api.dll'
    @{
        Name = $Name; File = 'dotnet'; Dir = $directory
        Args = ('"{0}" --urls http://localhost:5213 --environment Development' -f $dll)
    }
}

<#
.SYNOPSIS
Reactの手動確認が実行するビルド・起動順序の期待値を作ります。
.PARAMETER Root
テスト用リポジトリのルートディレクトリ。
.OUTPUTS
System.Collections.Hashtable
APIと共有Domainのビルド、およびAPIとViteの起動設定。
#>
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

<#
.SYNOPSIS
Blazorの手動確認が実行するビルド・起動順序の期待値を作ります。
.PARAMETER Root
テスト用リポジトリのルートディレクトリ。
.OUTPUTS
System.Collections.Hashtable
APIとBlazorのビルド・起動設定。
#>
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

<#
.SYNOPSIS
起動直後の終了を観測した診断と、呼び出し元に表示する失敗診断を照合します。
.PARAMETER Tested
Invoke-CheckFixtureが返した観測結果。
.PARAMETER Expected
終了コード、標準エラー、含有・パターン一致・非含有の期待診断を保持する表。
.PARAMETER CaseName
失敗したシナリオを特定するための表示名。
.NOTES
いずれかの診断が期待と異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
画面として開くよう要求したURLと、呼び出し元に通知された失敗の内容を照合します。
.PARAMETER Tested
Invoke-CheckFixtureが返した観測結果。
.PARAMETER ExpectedFailure
失敗時に含まれるべき例外メッセージ。成功を期待するときは空にします。
.PARAMETER ExpectedShownUri
表示を期待する画面URL。開かない条件では空にします。
.PARAMETER CaseName
失敗したシナリオを特定するための表示名。
.NOTES
観測した表示先や終了理由が期待と異なれば例外とします。
#>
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
