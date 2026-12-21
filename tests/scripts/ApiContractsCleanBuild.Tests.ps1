#Requires -Version 7.0
param([string[]]$AdditionalSourceFiles = @())
$ErrorActionPreference = 'Stop'

<#
.SYNOPSIS
生成済みDTOのないソースをビルドし、その成果物の型を利用側から参照できることを確認します。
.NOTES
.NET SDK、Git、ツール復元に必要な環境を前提とします。一時ディレクトリで実行します。未追跡の必要なソースはAdditionalSourceFilesで指定します。
#>
function Test-CleanDotnetBuildGeneratesApiContracts {
    $fixture = Arrange-CleanApiContractsSource
    try {
        Push-Location $fixture
        try {
            dotnet tool restore
            if ($LASTEXITCODE -ne 0) { throw 'ツールの復元に失敗しました。' }
            dotnet build src/api/dotnet/Kizamu.Api.Contracts/Kizamu.Api.Contracts.csproj --output (Join-Path $fixture 'contract-output')
            if ($LASTEXITCODE -ne 0) { throw '.NET契約プロジェクトのビルドに失敗しました。' }
            $consumer = Arrange-ApiContractsConsumer $fixture
            dotnet build $consumer
            if ($LASTEXITCODE -ne 0) { throw 'ビルド成果物のDTOを利用側から参照できません。' }
        }
        finally { Pop-Location }
    }
    finally { Remove-Item -LiteralPath $fixture -Recurse -Force }
}

<#
.SYNOPSIS
追跡中のソースと明示された未追跡ソースを複製し、生成DTOを除いた一時環境を準備します。
.OUTPUTS
System.String
一時ソースのルートディレクトリ。
.NOTES
削除済みの追跡ファイルは複製せず、追跡ファイルの未コミット変更は現在の内容を複製します。リンクやソース外のパスは受け付けません。
#>
function Arrange-CleanApiContractsSource {
    $source = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
    $fixture = Join-Path ([IO.Path]::GetTempPath()) "kizamu-api-contracts-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $fixture | Out-Null
    try {
        $start = [System.Diagnostics.ProcessStartInfo]::new('git')
        $start.WorkingDirectory = $source
        $start.UseShellExecute = $false
        $start.RedirectStandardOutput = $true
        $start.RedirectStandardError = $true
        foreach ($argument in @('ls-files', '--cached', '-z')) { $start.ArgumentList.Add($argument) }
        $process = [System.Diagnostics.Process]::Start($start)
        try {
            $tracked = $process.StandardOutput.ReadToEnd()
            $errorText = $process.StandardError.ReadToEnd()
            $process.WaitForExit()
            if ($process.ExitCode -ne 0) { throw "追跡ファイルを取得できません: $errorText" }
        }
        finally { $process.Dispose() }

        $files = @($tracked.Split([char]0, [StringSplitOptions]::RemoveEmptyEntries)) + $AdditionalSourceFiles
        foreach ($file in $files | Select-Object -Unique) {
            $relative = $file.Replace('/', [IO.Path]::DirectorySeparatorChar)
            if ($relative -in @(
                'src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs'.Replace('/', [IO.Path]::DirectorySeparatorChar),
                'src/api/typescript/apiContracts.d.ts'.Replace('/', [IO.Path]::DirectorySeparatorChar)
            )) { continue }
            if ([IO.Path]::IsPathRooted($relative)) { throw "相対パスではありません: $file" }
            $path = [IO.Path]::GetFullPath((Join-Path $source $relative))
            if (-not $path.StartsWith($source + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
                throw "ソース外のパスは指定できません: $file"
            }
            $current = $path
            while ($current -ne $source) {
                if (Test-Path -LiteralPath $current) {
                    if ((Get-Item -LiteralPath $current -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
                        throw "リンクは複製できません: $file"
                    }
                }
                $current = [IO.Path]::GetDirectoryName($current)
            }
            if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
                if ($file -in $AdditionalSourceFiles) { throw "追加ソースが存在しません: $file" }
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
契約プロジェクトのビルド済みDLLから生成DTOを参照する利用側プロジェクトを準備します。
.PARAMETER Root
テスト用の一時ソースのルートディレクトリ。
.OUTPUTS
System.String
利用側プロジェクトのパス。
.NOTES
プロジェクト参照による再ビルドは行わず、最初のビルドで生成されたDLLを参照します。
#>
function Arrange-ApiContractsConsumer([string]$Root) {
    $directory = Join-Path $Root 'contract-consumer'
    New-Item -Item Directory -Path $directory | Out-Null
    @"
<Project Sdk="Microsoft.NET.Sdk">
  <ItemGroup>
    <Reference Include="Kizamu.Api.Contracts">
      <HintPath>../contract-output/Kizamu.Api.Contracts.dll</HintPath>
    </Reference>
  </ItemGroup>
</Project>
"@ | Set-Content -LiteralPath (Join-Path $directory 'Consumer.csproj') -Encoding utf8NoBOM
    'public class Consumer { public System.Type Contract => typeof(Kizamu.Api.Contracts.ProjectResponse); }' |
        Set-Content -LiteralPath (Join-Path $directory 'Consumer.cs') -Encoding utf8NoBOM
    return (Join-Path $directory 'Consumer.csproj')
}

Test-CleanDotnetBuildGeneratesApiContracts
