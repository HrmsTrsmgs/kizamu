#Requires -Version 7.0

<#
.SYNOPSIS
Summarizes physical lines and implementation steps in the current working tree.
.DESCRIPTION
Counts current Git tracked and non-ignored untracked files under src, tests, and scripts.
Generated files under src/api are excluded. Comment and string classification is lexical and
may be approximate for files mixing language syntaxes (for example Razor with embedded code),
PowerShell here-strings, and language-specific interpolated or verbatim string forms.
Supported extensions are .cs, .ts, .tsx, .mts, .cts, .js, .jsx, .mjs, .cjs, .razor,
.html, .css, and .ps1. A step is a nonblank physical line containing code; code with an
inline comment still counts as one step.
.PARAMETER AsObject
Return rows with Scope, Language, Files, TotalLines, BlankLines, CommentLines, and Steps.
.EXAMPLE
./scripts/Count-Steps.ps1
.EXAMPLE
./scripts/Count-Steps.ps1 -AsObject | Format-Table
#>
[CmdletBinding()]
param([switch]$AsObject)

$ErrorActionPreference = 'Stop'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))

<#
.SYNOPSIS
ソースの物理行をコード・コメント・空行に分類します。
.PARAMETER Lines
同じファイルの物理行を先頭から並べた文字列配列。
.PARAMETER Language
分類対象のソース言語。
.OUTPUTS
System.String
各入力行に対するCode、CommentまたはBlankを同じ順序で返します。
.NOTES
複数行のコメントや文字列も考慮しますが、言語による字句構造の違いがあるため分類結果は近似です。
#>
function Get-LineKinds([string[]]$Lines, [string]$Language) {
    $blockEnd = $null
    $stringEnd = $null
    $stringAllowsEscape = $false
    $kinds = [Collections.Generic.List[string]]::new()

    foreach ($line in $Lines) {
        $hasCode = $false
        for ($i = 0; $i -lt $line.Length; $i++) {
            $ch = $line[$i]
            $next = if ($i + 1 -lt $line.Length) { $line[$i + 1] } else { [char]0 }
            $third = if ($i + 2 -lt $line.Length) { $line[$i + 2] } else { [char]0 }

            if ($null -ne $blockEnd) {
                if ($line.Substring($i).StartsWith($blockEnd, [StringComparison]::Ordinal)) {
                    $i += $blockEnd.Length - 1
                    $blockEnd = $null
                }
                continue
            }

            if ($null -ne $stringEnd) {
                $hasCode = $true
                if ($line.Substring($i).StartsWith($stringEnd, [StringComparison]::Ordinal)) {
                    $i += $stringEnd.Length - 1
                    $stringEnd = $null
                    $stringAllowsEscape = $false
                } elseif ($stringAllowsEscape -and $ch -eq '\') {
                    $i++
                }
                continue
            }

            if ([char]::IsWhiteSpace($ch)) { continue }
            if ($Language -eq 'PowerShell' -and $ch -eq '#') { break }
            if ($Language -in 'C#','TypeScript','JavaScript','CSS','Razor' -and $ch -eq '/' -and $next -eq '/') { break }
            if ($Language -in 'C#','TypeScript','JavaScript','CSS','Razor' -and $ch -eq '/' -and $next -eq '*') {
                $blockEnd = '*/'; $i++; continue
            }
            if ($Language -in 'HTML','Razor' -and $line.Substring($i).StartsWith('<!--', [StringComparison]::Ordinal)) {
                $blockEnd = '-->'; $i += 3; continue
            }
            if ($Language -eq 'Razor' -and $line.Substring($i).StartsWith('@*', [StringComparison]::Ordinal)) {
                $blockEnd = '*@'; $i++; continue
            }
            if ($Language -eq 'PowerShell' -and $line.Substring($i).StartsWith('<#', [StringComparison]::Ordinal)) {
                $blockEnd = '#>'; $i++; continue
            }

            if ($Language -eq 'C#' -and $ch -eq '@' -and $next -eq '"') {
                $hasCode = $true; $stringEnd = '"'; $stringAllowsEscape = $false; $i++; continue
            }
            if ($Language -eq 'C#' -and $ch -eq '"' -and $next -eq '"' -and $third -eq '"') {
                $quoteCount = 3
                while ($i + $quoteCount -lt $line.Length -and $line[$i + $quoteCount] -eq '"') { $quoteCount++ }
                $stringEnd = '"' * $quoteCount; $stringAllowsEscape = $false; $hasCode = $true; $i += $quoteCount - 1; continue
            }
            if ($Language -in 'TypeScript','JavaScript' -and $ch -eq '`') {
                $stringEnd = '`'; $stringAllowsEscape = $true; $hasCode = $true; continue
            }
            if ($ch -eq '"' -or $ch -eq "'") {
                $hasCode = $true; $stringEnd = [string]$ch; $stringAllowsEscape = $true; continue
            }
            $hasCode = $true
        }
        if ($stringEnd -in '"', "'") { $stringEnd = $null; $stringAllowsEscape = $false }
        $kinds.Add($(if ($hasCode) { 'Code' } elseif ($line.Trim().Length -eq 0) { 'Blank' } else { 'Comment' }))
    }
    $kinds.ToArray()
}

$files = @(& git -C $repositoryRoot -c core.quotepath=false ls-files --cached --others --exclude-standard --deduplicate -- src tests scripts)
if ($LASTEXITCODE -ne 0) { throw 'Git から作業ファイル一覧を取得できませんでした。' }

$counts = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
foreach ($relativePath in $files) {
    if ([string]::IsNullOrWhiteSpace($relativePath) -or $relativePath -match '^src/api/') { continue }
    $fullPath = Join-Path $repositoryRoot $relativePath
    if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) { continue }
    $extension = [IO.Path]::GetExtension($relativePath).ToLowerInvariant()
    $language = switch ($extension) {
        '.cs' { 'C#' }
        { $_ -in '.ts', '.tsx', '.mts', '.cts' } { 'TypeScript' }
        { $_ -in '.js', '.jsx', '.mjs', '.cjs' } { 'JavaScript' }
        '.razor' { 'Razor' }
        '.html' { 'HTML' }
        '.css' { 'CSS' }
        '.ps1' { 'PowerShell' }
        default { $null }
    }
    if ($null -eq $language) { continue }
    $scope = ($relativePath -split '[\\/]')[0]
    $key = "$scope`0$language"
    if (-not $counts.ContainsKey($key)) {
        $counts[$key] = [pscustomobject]@{ Scope=$scope; Language=$language; Files=0; TotalLines=0; BlankLines=0; CommentLines=0; Steps=0 }
    }
    $row = $counts[$key]
    $row.Files++
    $content = [IO.File]::ReadAllText($fullPath)
    if ($content.Length -eq 0) { continue }
    $lines = [regex]::Split($content, "\r\n|\n|\r")
    if ($content.EndsWith("`n") -or $content.EndsWith("`r")) { $lines = $lines[0..($lines.Length - 2)] }
    foreach ($kind in (Get-LineKinds $lines $language)) {
        $row.TotalLines++
        if ($kind -eq 'Blank') { $row.BlankLines++ }
        elseif ($kind -eq 'Comment') { $row.CommentLines++ }
        else { $row.Steps++ }
    }
}

$rows = @($counts.Values | Sort-Object @{Expression={ @('src','tests','scripts').IndexOf($_.Scope) }}, @{Expression={ $_.Language }})
$total = [pscustomobject]@{
    Scope='Total'; Language='All'; Files=0; TotalLines=0; BlankLines=0; CommentLines=0; Steps=0
}
foreach ($row in $rows) {
    $total.Files += $row.Files; $total.TotalLines += $row.TotalLines; $total.BlankLines += $row.BlankLines
    $total.CommentLines += $row.CommentLines; $total.Steps += $row.Steps
}
$result = @($rows) + $total
if ($AsObject) { $result; exit }
$result | Format-Table -AutoSize | Out-String | Write-Host
