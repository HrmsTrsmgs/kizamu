#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$counterCommand = 'scripts/Count-Steps.ps1'

function Test-CountsCurrentSourceLinesByScopeAndLanguage([string]$RepositoryRoot) {
    $sourceScript = Join-Path $PSScriptRoot "../../$counterCommand"
    if (-not (Test-Path -LiteralPath $sourceScript -PathType Leaf)) {
        throw "$counterCommand -AsObject で行数レポートを取得できません。公開コマンドがありません。"
    }

    $deletedFile = 'src/Deleted.cs'
    $ignoredFile = 'src/Ignored.cs'
    $fixture = @{
        RepositoryRoot = $RepositoryRoot
        CounterScript = $sourceScript
        IndexedFiles = @{
            'src/Greeting.cs' = 'class PreviousGreeting { }'
            $deletedFile = 'class Deleted { }'
            'src/api/typescript/Generated.ts' = 'export const generated = true;'
        }
        WorkingFiles = @{
            'src/Greeting.cs' = @(
                '   '
                '// Greeting'
                '/* Description'
                ' */'
                'namespace Sample; // Inline comment'
                'class Greeting { }'
            ) -join "`r`n"
            $ignoredFile = 'class Ignored { }'
            'src/Page.html' = @(
                '<!--'
                'Page description'
                '-->'
                '<main>Greeting</main>'
            ) -join "`n"
            'src/View.razor' = @(
                '@*'
                'View description'
                '*@'
                '<h1>Greeting</h1>'
            ) -join "`n"
            'tests/GreetingTests.cs' = 'class GreetingTests { }'
            'tests/あいさつ Greeting.test.ts' = @(
                'const text = "/*";'
                'const url = "https://example.test";'
                '// A comment'
            ) -join "`n"
            'scripts/Greet.ps1' = @(
                '# Greeting'
                '<#'
                'Greeting description'
                '#>'
                "Write-Output 'hello'"
                ''
            ) -join "`n"
        }
        DeletedFile = $deletedFile
        IgnoredFile = $ignoredFile
    }
    $scriptPath = ArrangeForTest-CountsCurrentSourceLinesByScopeAndLanguage @fixture

    $actual = @(& $scriptPath -AsObject)

    $expected = @'
Scope,Language,Files,TotalLines,BlankLines,CommentLines,Steps
src,C#,1,6,1,3,2
src,HTML,1,4,0,3,1
src,Razor,1,4,0,3,1
tests,C#,1,1,0,0,1
tests,TypeScript,1,3,0,1,2
scripts,PowerShell,1,5,0,4,1
Total,All,6,23,1,14,8
'@ | ConvertFrom-Csv
    $columns = $expected[0].PSObject.Properties.Name
    $differences = @(Compare-Object -ReferenceObject $expected -DifferenceObject $actual -Property $columns -CaseSensitive)
    if ($differences.Count -ne 0) {
        $details = $differences | Format-Table -AutoSize | Out-String
        throw "作業ツリーの行数レポートが期待値と異なります。`n$details"
    }
    Write-Output '作業ツリーのソースを対象領域と言語ごとに集計します。'
}

function ArrangeForTest-CountsCurrentSourceLinesByScopeAndLanguage {
    param(
        [string]$RepositoryRoot,
        [string]$CounterScript,
        [hashtable]$IndexedFiles,
        [hashtable]$WorkingFiles,
        [string]$DeletedFile,
        [string]$IgnoredFile
    )

    git -C $RepositoryRoot init --quiet
    if ($LASTEXITCODE -ne 0) { throw 'テスト用のGitリポジトリを初期化できませんでした。' }

    ArrangeSourceFiles $RepositoryRoot $IndexedFiles
    git -C $RepositoryRoot -c core.autocrlf=false add -- $IndexedFiles.Keys
    if ($LASTEXITCODE -ne 0) { throw 'テスト用の追跡ファイルをGitに登録できませんでした。' }

    ArrangeSourceFiles $RepositoryRoot $WorkingFiles
    Remove-Item -LiteralPath (Join-Path $RepositoryRoot $DeletedFile)
    [IO.File]::WriteAllText((Join-Path $RepositoryRoot '.gitignore'), "/$counterCommand`n/$IgnoredFile`n")

    $scriptPath = Join-Path $RepositoryRoot $counterCommand
    Copy-Item -LiteralPath $CounterScript -Destination $scriptPath
    $scriptPath
}

function ArrangeSourceFiles([string]$RepositoryRoot, [hashtable]$Files) {
    foreach ($file in $Files.GetEnumerator()) {
        $path = Join-Path $RepositoryRoot $file.Key
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        [IO.File]::WriteAllText($path, $file.Value)
    }
}

$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$repositoryPath = Join-Path $tempRoot "kizamu-count-steps-$([guid]::NewGuid().ToString('N'))"
$null = [IO.Directory]::CreateDirectory($repositoryPath)
try {
    Test-CountsCurrentSourceLinesByScopeAndLanguage $repositoryPath
} finally {
    $repository = Get-Item -LiteralPath $repositoryPath
    $pathComparison = if ($IsWindows) {
        [StringComparison]::OrdinalIgnoreCase
    } else {
        [StringComparison]::Ordinal
    }
    if (
        -not [string]::Equals($repository.FullName, $repositoryPath, $pathComparison) -or
        ($repository.Attributes -band [IO.FileAttributes]::ReparsePoint)
    ) {
        throw '削除対象がテスト専用の一時リポジトリであることを確認できませんでした。'
    }
    Remove-Item -LiteralPath $repository.FullName -Recurse -Force
}
