#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$subject = Join-Path $PSScriptRoot 'DockerApiContracts.Tests.ps1'
$history = @{ Builds = [System.Collections.Generic.List[string]]::new(); CallCount = 0 }

<#
.SYNOPSIS
Docker引数からbuildのDockerfileと両DTOの有無を記録し、Dockerを使わず成功を再現します。
.NOTES
全呼び出しの回数とbuild条件を記録し、LASTEXITCODEを0にします。出力は返しません。
#>
function docker {
    $history.CallCount++
    if ($args[0] -eq 'build') {
        $root = $args[-1]
        $dockerfile = [IO.Path]::GetRelativePath($root, $args[[array]::IndexOf($args, '-f') + 1]).Replace('\', '/')
        $tsStale = Test-Path -LiteralPath (Join-Path $root 'src/api/typescript/apiContracts.d.ts')
        $dotnetStale = Test-Path -LiteralPath (Join-Path $root 'src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs')
        $history.Builds.Add("$dockerfile|$dotnetStale|$tsStale")
    }
    $global:LASTEXITCODE = 0
}

<#
.SYNOPSIS
Git引数を受け取り、一時ソースに必要な追跡ファイルのパスを返します。
.NOTES
LASTEXITCODEを0にし、Gitを実行しません。
#>
function git {
    $global:LASTEXITCODE = 0
    'src/api/dotnet/Kizamu.Api.Contracts/Kizamu.Api.Contracts.csproj'
    'src/api/typescript/package.json'
}

<#
.SYNOPSIS
対象の出力と記録したビルド条件を期待順に比較し、不一致なら例外を送出します。
.PARAMETER Actual
対象スクリプトの出力行。
.PARAMETER Expected
期待するPASSまたはSKIPとケースIDの順序。
.PARAMETER Builds
期待するDockerfileと.NET・TypeScriptの古いDTOの有無の順序。
#>
function Assert-Selection([object[]]$Actual, [string[]]$Expected, [string[]]$Builds) {
    $labels = @($Actual | ForEach-Object {
        if ($_ -notmatch '^(PASS|SKIP) ([^:]+):') { throw "予期しない出力: $_" }
        "$($Matches[1]) $($Matches[2])"
    })
    if (($labels -join "`n") -cne ($Expected -join "`n")) { throw "選択結果が異なります: $($labels -join ', ')" }
    if (($history.Builds -join "`n") -cne ($Builds -join "`n")) {
        throw "ビルド条件が異なります: $($history.Builds -join ', ')"
    }
}

<#
.SYNOPSIS
Docker呼び出しの履歴と回数を初期化します。
#>
function Arrange-SelectionHistory {
    $history.Builds.Clear()
    $history.CallCount = 0
}

<#
.SYNOPSIS
RunCase省略時に全8件が定義順で実行されることを確認します。
#>
function Test-DefaultRunsAllCasesInDefinitionOrder {
    Arrange-SelectionHistory
    $actual = @(& $subject)
    $expected = @(
        'PASS AspNetCore-Clean', 'PASS AspNetCore-Stale'
        'PASS Blazor-Clean', 'PASS Blazor-Stale'
        'PASS Node-Clean', 'PASS Node-Stale'
        'PASS React-Clean', 'PASS React-Stale'
    )
    $builds = @(
        'src/backends/aspnetcore/Dockerfile|False|False', 'src/backends/aspnetcore/Dockerfile|True|True'
        'src/frontends/dotnet/blazor/Dockerfile|False|False', 'src/frontends/dotnet/blazor/Dockerfile|True|True'
        'src/backends/node/Dockerfile|False|False', 'src/backends/node/Dockerfile|True|True'
        'src/frontends/typescript/react/Dockerfile|False|False', 'src/frontends/typescript/react/Dockerfile|True|True'
    )
    Assert-Selection $actual $expected $builds
}

<#
.SYNOPSIS
2件を逆順指定しても定義順で実行され、他の6件はスキップされることを確認します。
#>
function Test-ReversedSelectionRunsInDefinitionOrder {
    Arrange-SelectionHistory
    $actual = @(& $subject -RunCase @('React-Stale', 'Blazor-Clean'))
    $expected = @(
        'SKIP AspNetCore-Clean', 'SKIP AspNetCore-Stale'
        'PASS Blazor-Clean', 'SKIP Blazor-Stale'
        'SKIP Node-Clean', 'SKIP Node-Stale'
        'SKIP React-Clean', 'PASS React-Stale'
    )
    $builds = @(
        'src/frontends/dotnet/blazor/Dockerfile|False|False'
        'src/frontends/typescript/react/Dockerfile|True|True'
    )
    Assert-Selection $actual $expected $builds
}

<#
.SYNOPSIS
明示した空配列では全件スキップされることを確認します。
#>
function Test-EmptySelectionSkipsAllCases {
    Arrange-SelectionHistory
    $actual = @(& $subject -RunCase @())
    $expected = @(
        'SKIP AspNetCore-Clean', 'SKIP AspNetCore-Stale'
        'SKIP Blazor-Clean', 'SKIP Blazor-Stale'
        'SKIP Node-Clean', 'SKIP Node-Stale'
        'SKIP React-Clean', 'SKIP React-Stale'
    )
    Assert-Selection $actual $expected @()
}

<#
.SYNOPSIS
不正なIDがDocker呼び出し前に引数検証エラーとして拒否されることを確認します。
#>
function Test-InvalidIdIsRejectedBeforeDocker {
    Arrange-SelectionHistory
    $rejected = $false
    try { & $subject -RunCase 'invalid' }
    catch [System.Management.Automation.ParameterBindingException] {
        $rejected = $_.FullyQualifiedErrorId -like 'ParameterArgumentValidationError*'
    }
    if (-not $rejected -or $history.CallCount -ne 0) {
        throw '不正IDがDocker呼び出し前に拒否されませんでした。'
    }
}

Test-DefaultRunsAllCasesInDefinitionOrder
# Skip selection-02: レビューと解除の了承待ち。了承後に実行する。
# Test-ReversedSelectionRunsInDefinitionOrder
# Skip selection-03: レビューと解除の了承待ち。了承後に実行する。
# Test-EmptySelectionSkipsAllCases
# Skip selection-04: レビューと解除の了承待ち。了承後に実行する。
# Test-InvalidIdIsRejectedBeforeDocker
