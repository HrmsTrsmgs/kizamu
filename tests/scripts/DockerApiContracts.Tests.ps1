#Requires -Version 7.0
param(
    [ValidateSet('AspNetCore-Clean', 'AspNetCore-Stale', 'Blazor-Clean', 'Blazor-Stale', 'Node-Clean', 'Node-Stale', 'React-Clean', 'React-Stale')]
    [string[]]$RunCase = @('AspNetCore-Clean', 'AspNetCore-Stale', 'Blazor-Clean', 'Blazor-Stale', 'Node-Clean', 'Node-Stale', 'React-Clean'),
    [string[]]$AdditionalSourceFiles = @()
)
$ErrorActionPreference = 'Stop'

<#
.SYNOPSIS
追跡中の現在のソースと明示された追加ソースだけを一時ディレクトリに複製します。
.PARAMETER AdditionalFiles
追加する未追跡ソースのリポジトリからの相対パス。
.OUTPUTS
System.String
作成した一時ソースのルート。
.NOTES
生成DTO、削除済みファイル、リンクは複製しません。呼び出し元は戻り値のディレクトリを削除します。
#>
function Arrange-DockerBuildSource([string[]]$AdditionalFiles) {
    $source = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
    $fixture = Join-Path ([IO.Path]::GetTempPath()) "kizamu-docker-contracts-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $fixture | Out-Null
    try {
        $tracked = @(git -C $source -c core.quotepath=false ls-files)
        if ($LASTEXITCODE -ne 0) { throw '追跡ファイルを取得できません。' }
        foreach ($file in @($tracked + $AdditionalFiles | Select-Object -Unique)) {
            $relative = $file.Replace('/', [IO.Path]::DirectorySeparatorChar)
            if ($relative -in @(
                'src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs'.Replace('/', [IO.Path]::DirectorySeparatorChar),
                'src/api/typescript/apiContracts.d.ts'.Replace('/', [IO.Path]::DirectorySeparatorChar)
            )) { continue }
            if ([IO.Path]::IsPathRooted($relative)) { throw '追加ソースには相対パスを指定してください。' }
            $path = [IO.Path]::GetFullPath((Join-Path $source $relative))
            if (-not $path.StartsWith($source + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
                throw 'ソース外のパスは指定できません。'
            }
            $current = $path
            while ($current -ne $source) {
                if ((Test-Path -LiteralPath $current) -and ((Get-Item -LiteralPath $current -Force).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
                    throw 'リンクは複製できません。'
                }
                $current = [IO.Path]::GetDirectoryName($current)
            }
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
                if ($file -in $AdditionalFiles) { throw '追加ソースが存在しません。' }
                continue
            }
            $destination = Join-Path $fixture $relative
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

<#
.SYNOPSIS
指定Dockerfileのイメージをキャッシュなしで構築し成功を確認します。
.PARAMETER Root
分離されたビルドコンテキスト。
.PARAMETER Dockerfile
コンテキストからのDockerfileの相対パス。
.PARAMETER Scenario
診断に使用する入力条件。
.NOTES
Docker Linux Engineとベースイメージ・依存パッケージの取得環境を必要とします。検証専用の一意なタグだけを削除します。
#>
function Assert-DockerBuild([string]$Root, [string]$Dockerfile, [string]$Scenario) {
    $imageTag = "kizamu-contract-test:$([guid]::NewGuid().ToString('N'))"
    try {
        $output = @(docker build --no-cache --progress plain --tag $imageTag -f (Join-Path $Root $Dockerfile) $Root 2>&1)
        $exitCode = $LASTEXITCODE
        if ($exitCode -ne 0) {
            $diagnostics = $output | Out-String
            if ($diagnostics -match 'TS2322') { Write-Output 'TS2322が発生しました。DTOの検証は未完了です。' }
            throw "$Scenario のDockerビルドに失敗しました。`n$diagnostics"
        }
    }
    finally {
        try {
            $cleanupOutput = @(docker image rm $imageTag 2>&1)
            if ($LASTEXITCODE -ne 0) {
                Write-Warning -WarningAction Continue "検証用タグの削除に失敗しました: $imageTag`n$($cleanupOutput | Out-String)"
            }
        }
        catch { Write-Warning -WarningAction Continue "検証用タグの削除に失敗しました: $imageTag`n$($_.Exception.Message)" }
    }
}

<#
.SYNOPSIS
生成DTOなし、または壊れた古いホストDTOありの条件で指定Dockerfileをビルドします。
.PARAMETER Dockerfile
検証するDockerfileの相対パス。
.PARAMETER Stale
古いホストDTOを配置する場合はtrue、それ以外はfalse。
.NOTES
生成DTOを持たない追跡ソースから始め、古いDTOにはコンパイルできない内容を与えます。ビルド成功により古いDTOに依存せず必要な型を利用できることを確認します。
#>
function Test-DockerBuildGeneratesApiContracts([string]$Dockerfile, [bool]$Stale) {
    $fixture = Arrange-DockerBuildSource $AdditionalSourceFiles
    try {
        $scenario = '生成DTOなし'
        if ($Stale) {
            $dotnetDto = Join-Path $fixture 'src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs'
            $typescriptDto = Join-Path $fixture 'src/api/typescript/apiContracts.d.ts'
            'This stale host DTO must not compile.' | Set-Content -LiteralPath $dotnetDto -Encoding utf8NoBOM
            'This stale host DTO must not compile.' | Set-Content -LiteralPath $typescriptDto -Encoding utf8NoBOM
            $scenario = '壊れた古いホストDTOあり'
        }
        Assert-DockerBuild $fixture $Dockerfile $scenario
    }
    finally { Remove-Item -LiteralPath $fixture -Recurse -Force }
}

# このスクリプトは既存の通常テスト実行経路に未登録です。AspNetCore、Blazor、Nodeの各ケースとReact-Cleanを既定で実行し、React-StaleはRunCaseで個別に有効化します。
$cases = @(
    @{ Id = 'AspNetCore-Clean'; Dockerfile = 'src/backends/aspnetcore/Dockerfile'; Stale = $false },
    @{ Id = 'AspNetCore-Stale'; Dockerfile = 'src/backends/aspnetcore/Dockerfile'; Stale = $true },
    @{ Id = 'Blazor-Clean'; Dockerfile = 'src/frontends/dotnet/blazor/Dockerfile'; Stale = $false },
    @{ Id = 'Blazor-Stale'; Dockerfile = 'src/frontends/dotnet/blazor/Dockerfile'; Stale = $true },
    @{ Id = 'Node-Clean'; Dockerfile = 'src/backends/node/Dockerfile'; Stale = $false },
    @{ Id = 'Node-Stale'; Dockerfile = 'src/backends/node/Dockerfile'; Stale = $true },
    @{ Id = 'React-Clean'; Dockerfile = 'src/frontends/typescript/react/Dockerfile'; Stale = $false },
    @{ Id = 'React-Stale'; Dockerfile = 'src/frontends/typescript/react/Dockerfile'; Stale = $true }
)
foreach ($case in $cases) {
    if ($RunCase -notcontains $case.Id) {
        Write-Output "SKIP $($case.Id): Docker個別ビルドの生成DTO対応が未実施。対象例のRed開始時に -RunCase $($case.Id) で有効化します。"
        continue
    }
    Test-DockerBuildGeneratesApiContracts $case.Dockerfile $case.Stale
    Write-Output "PASS $($case.Id): 指定条件でDockerビルドが成功しました。"
}