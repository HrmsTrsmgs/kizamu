#Requires -Version 7.0
$ErrorActionPreference = 'Stop'

<#
.SYNOPSIS
生成DTOがない状態からCI検証を開始したとき、最初のnpm検証前にTypeScript DTOが生成されることを確認します。
.NOTES
Git、.NET SDK、Node.js、復元済みのTypeScriptコンパイラ、ローカルツールの復元に必要な環境を前提とします。追跡中の現在のソースを一時ディレクトリに複製し、.NETのホームとNuGetパッケージを隔離して検証します。
#>
function Test-CiPreparesTypeScriptContractsBeforeNpm {
    $fixture = Arrange-CleanCiSource
    $previousDotnetHome = $env:DOTNET_CLI_HOME
    $previousNugetPackages = $env:NUGET_PACKAGES
    try {
        $env:DOTNET_CLI_HOME = Join-Path $fixture 'dotnet-home'
        $env:NUGET_PACKAGES = Join-Path $fixture 'nuget-packages'
        Push-Location $fixture
        try {
            $npmObservation = @{ Reached = $false }
            try {
                & (Join-Path $fixture 'scripts/Test-CI.ps1')
                throw 'npm検証に到達せずにCIスクリプトが終了しました。'
            }
            catch {
                if ($_.Exception.Message -ne 'npm検証の観測完了') { throw }
            }
            if (-not $npmObservation.Reached) { throw 'npm検証に到達しませんでした。' }
        }
        finally { Pop-Location }
    }
    finally {
        $env:DOTNET_CLI_HOME = $previousDotnetHome
        $env:NUGET_PACKAGES = $previousNugetPackages
        Remove-Item -LiteralPath $fixture -Recurse -Force
    }
}

<#
.SYNOPSIS
CI入口の最初のnpm呼び出しで生成されたProjectResponse型をコンパイルして確認し、それ以降の検証を実行せずに停止します。
.PARAMETER Arguments
CI入口から渡されたnpmの引数。
#>
function npm {
    param([Parameter(ValueFromRemainingArguments)][string[]]$Arguments)
    $npmObservation.Reached = $true
    if (-not (Test-Path -LiteralPath 'src/api/typescript/apiContracts.d.ts' -PathType Leaf)) {
        throw '最初のnpm検証より前にTypeScript DTOが生成されていません。'
    }
    $consumer = Join-Path (Get-Location) 'ci-contract-consumer.ts'
    $typeRoots = Join-Path (Get-Location) 'empty-types'
    New-Item -ItemType Directory -Path $typeRoots | Out-Null
    @(
        'import type { ProjectResponse } from "./src/api/typescript/apiContracts";'
        'type Equal<A, B> = (<T>() => T extends A ? 1 : 2) extends (<T>() => T extends B ? 1 : 2) ? true : false;'
        'type Assert<T extends true> = T;'
        'type ProjectResponseHasExpectedFields = Assert<Equal<ProjectResponse, { id: string; name: string }>>;'
    ) | Set-Content -LiteralPath $consumer -Encoding utf8NoBOM
    $compiler = Join-Path $PSScriptRoot '../../node_modules/typescript/bin/tsc'
    if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'TypeScriptコンパイラがありません。' }
    node $compiler --noEmit --strict --typeRoots $typeRoots $consumer
    if ($LASTEXITCODE -ne 0) { throw '生成されたProjectResponse型を利用できません。' }
    throw 'npm検証の観測完了'
}

<#
.SYNOPSIS
追跡中の現在のソースを複製し、生成DTOのないCI検証用ディレクトリを作ります。
.OUTPUTS
System.String
一時ソースのルートディレクトリ。
.NOTES
削除済みの追跡ファイルは複製せず、未追跡ファイルやリンクは複製しません。
#>
function Arrange-CleanCiSource {
    $source = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
    $fixture = Join-Path ([IO.Path]::GetTempPath()) "kizamu-ci-contracts-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $fixture | Out-Null
    try {
        $files = @(git -C $source -c core.quotepath=false ls-files)
        if ($LASTEXITCODE -ne 0) { throw '追跡ファイルを取得できません。' }
        foreach ($file in $files) {
            if ($file -in @('src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs', 'src/api/typescript/apiContracts.d.ts')) { continue }
            $path = Join-Path $source $file
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { continue }
            $current = $path
            while ($current -ne $source) {
                if ((Get-Item -LiteralPath $current -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                    throw "リンクは複製できません: $file"
                }
                $current = [IO.Path]::GetDirectoryName($current)
            }
            $destination = Join-Path $fixture $file
            New-Item -ItemType Directory -Path ([IO.Path]::GetDirectoryName($destination)) -Force | Out-Null
            Copy-Item -LiteralPath $path -Destination $destination
        }
        return $fixture
    }
    catch {
        Remove-Item -LiteralPath $fixture -Recurse -Force
        throw
    }
}

Test-CiPreparesTypeScriptContractsBeforeNpm
