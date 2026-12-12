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
# 集計対象の領域。レポートの行はこの順に並べます。
$targetDirectories = @('src', 'tests', 'scripts')
# 集計行が持つ数値の列。レポートの列はこの順に並びます。
$countColumns = @('Files', 'TotalLines', 'BlankLines', 'CommentLines', 'Steps')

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
    $syntax = Get-LexicalSyntax $Language
    # 継続中のブロックコメント・文字列・HTMLのタグの構文と、ブロックコメントと文字列の終了の文字列。
    # どの中でもなければ$openはnull。タグは終了の文字列を持たず、タグを閉じる>と属性値の引用符で判断する。
    $open = $null
    $end = $null
    # HTMLのタグ内で開いている属性値の引用符。タグ外や属性値の外ではnull。
    $quote = $null
    # HTMLのタグの内側で、タグの終了または属性値の開始を表す文字。
    $tagDelimiters = [char[]]('>', '"', "'")
    $kinds = [Collections.Generic.List[string]]::new()

    foreach ($line in $Lines) {
        $hasCode = $false
        $i = 0
        while ($i -lt $line.Length) {
            $inTag = $null -ne $open -and $open.Kind -eq 'Tag'
            if ($inTag -and $null -ne $quote) {
                # 属性値の途中。同じ引用符で閉じるまでの文字はすべてコード。
                $hasCode = $true
                $close = $line.IndexOf($quote, $i)
                if ($close -lt 0) { break }
                $quote = $null
                $i = $close + 1
                continue
            }
            if ($inTag) {
                # 属性値の外。>でタグを閉じ、引用符で属性値を始める。
                $delimiter = $line.IndexOfAny($tagDelimiters, $i)
                $textEnd = if ($delimiter -lt 0) { $line.Length } else { $delimiter }
                if (-not [string]::IsNullOrWhiteSpace($line.Substring($i, $textEnd - $i))) { $hasCode = $true }
                if ($delimiter -lt 0) { break }
                $hasCode = $true
                if ($line[$delimiter] -eq '>') { $open = $null } else { $quote = $line[$delimiter] }
                $i = $delimiter + 1
                continue
            }
            if ($null -ne $open) {
                if ($open.Kind -eq 'String') { $hasCode = $true }
                $close = $line.IndexOf($end, $i, [StringComparison]::Ordinal)
                $escape = if ($open.AllowsEscape) { $line.IndexOf([char]'\', $i) } else { -1 }
                if ($escape -ge 0 -and ($close -lt 0 -or $escape -lt $close)) {
                    $i = $escape + 2
                } elseif ($close -ge 0) {
                    $i = $close + $end.Length
                    $open = $null
                } else {
                    break
                }
                continue
            }

            $match = $syntax.Opening.Match($line, $i)
            $codeEnd = if ($match.Success) { $match.Index } else { $line.Length }
            if (-not [string]::IsNullOrWhiteSpace($line.Substring($i, $codeEnd - $i))) { $hasCode = $true }
            if (-not $match.Success) { break }
            $rule = Find-MatchedRule $match $syntax.Rules
            if ($rule.Kind -eq 'LineComment') { break }
            if ($rule.Kind -eq 'Literal') {
                # 正規表現リテラルは一致した全体がコードで、継続中の構文にはならない。
                $hasCode = $true
                $i = $match.Index + $match.Length
                continue
            }
            if ($rule.Kind -in 'String', 'Tag') { $hasCode = $true }
            $open = $rule
            $end = $rule.End ?? $match.Value
            $i = $match.Index + $match.Length
        }
        if ($null -ne $open -and -not $open.Multiline) { $open = $null }
        $kinds.Add($(if ($hasCode) { 'Code' } elseif ($line.Trim().Length -eq 0) { 'Blank' } else { 'Comment' }))
    }
    $kinds.ToArray()
}

<#
.SYNOPSIS
言語ごとの、コメントと文字列の構文を返します。
.PARAMETER Language
ソース言語。
.OUTPUTS
System.Collections.Hashtable
Rulesは構文の一覧で、同じ位置で複数が当てはまる場合は先の構文を優先します。
各構文は種類(Kind: LineComment、BlockComment、String、HTMLのタグのTag、または一つの字句として扱う正規表現リテラルのLiteral)と開始の正規表現(Start)を持ちます。
ブロックコメント、文字列、タグは、複数行の可否(Multiline)も持ちます。
ブロックコメントと文字列は、終了の文字列(End。nullは開始に一致した文字列と同じ)と
逆斜線のエスケープの有無(AllowsEscape)も持ちます。タグは終了の文字列を持ちません。
Openingは構文の開始に一致する正規表現です。
#>
function Get-LexicalSyntax([string]$Language) {
    $slashLine = @{ Kind = 'LineComment'; Start = '//' }
    $slashBlock = @{ Kind = 'BlockComment'; Start = '/\*'; End = '*/'; Multiline = $true }
    $markupBlock = @{ Kind = 'BlockComment'; Start = '<!--'; End = '-->'; Multiline = $true }
    $razorBlock = @{ Kind = 'BlockComment'; Start = '@\*'; End = '*@'; Multiline = $true }
    $hashLine = @{ Kind = 'LineComment'; Start = '#' }
    $hashBlock = @{ Kind = 'BlockComment'; Start = '<#'; End = '#>'; Multiline = $true }
    $verbatimString = @{ Kind = 'String'; Start = '@"'; End = '"'; AllowsEscape = $false; Multiline = $false }
    $rawString = @{ Kind = 'String'; Start = '"{3,}'; AllowsEscape = $false; Multiline = $true }
    $templateString = @{ Kind = 'String'; Start = '`'; AllowsEscape = $true; Multiline = $true }
    # 引用符の文字列は、HTML以外の言語に共通です。HTMLではタグの内側の属性値だけを文字列にします。
    $quotedString = @{ Kind = 'String'; Start = '["'']'; AllowsEscape = $true; Multiline = $false }
    # HTMLのタグ。タグの内側だけで引用符を文字列として扱い、タグの外の引用符は文字列の開始ではありません。
    $markupTag = @{ Kind = 'Tag'; Start = '<[/!]?[A-Za-z]'; Multiline = $true }
    # TypeScript/JavaScriptの正規表現リテラルを、一つの字句として扱う近似です。
    # 対象は直前が=（空白を挟んでもよい）の位置だけで、他の文脈（(、,、return、行頭など）は未対応のため除算として扱います。
    # 閉じる/とフラグまでを字句にし、文字クラス[...]の中の/は終端にしません。同じ行に閉じる/がなければ字句にしません。
    $regexLiteral = @{ Kind = 'Literal'; Start = '(?<==\s*)/(?![/*])(?:[^\\/\[\r\n]|\\.|\[(?:[^\\\]\r\n]|\\.)*\])+/[A-Za-z]*' }

    $slashComments = $slashLine, $slashBlock
    $ecmaScript = $slashComments + $templateString + $regexLiteral
    $languageRules = @{
        'C#' = $slashComments + $verbatimString + $rawString
        'TypeScript' = $ecmaScript
        'JavaScript' = $ecmaScript
        'CSS' = , $slashBlock
        'Razor' = $slashComments + $markupBlock + $razorBlock
        'HTML' = $markupBlock, $markupTag
        'PowerShell' = $hashLine, $hashBlock
    }
    $rules = @($languageRules[$Language])
    if ($Language -ne 'HTML') { $rules += $quotedString }
    $alternatives = for ($index = 0; $index -lt $rules.Count; $index++) { "(?<rule$index>$($rules[$index].Start))" }
    @{ Rules = $rules; Opening = [regex]::new($alternatives -join '|') }
}

<#
.SYNOPSIS
構文の開始に一致した結果から、当てはまった構文を返します。
.PARAMETER Match
Get-LexicalSyntaxが返したOpeningの、成功した一致結果。
.PARAMETER Rules
同じ戻り値のRules。
.OUTPUTS
System.Collections.Hashtable
一致した構文。
#>
function Find-MatchedRule([Text.RegularExpressions.Match]$Match, [object[]]$Rules) {
    for ($index = 0; $index -lt $Rules.Count; $index++) {
        if ($Match.Groups["rule$index"].Success) { return $Rules[$index] }
    }
}

<#
.SYNOPSIS
集計対象の領域にある、現在の作業ツリーのファイルを列挙します。
.OUTPUTS
System.String
追跡中のファイルと無視対象でない未追跡ファイルの、リポジトリルートからの相対パス。
作業ツリーに存在しないファイルと、src/api配下の生成ファイルは含みません。
.NOTES
Gitから一覧を取得できない場合は例外を送出します。
呼び出し元のコンソール出力の文字コードによらず、ASCII以外の文字を含むファイル名も列挙します。
実行中は [Console]::OutputEncoding を一時的に変更し、失敗した場合も含めて元の値に戻します。
#>
function Get-SourceFiles {
    $previousEncoding = [Console]::OutputEncoding
    try {
        # PowerShellは外部コマンドの出力をOutputEncodingで解釈するため、GitのUTF-8出力に合わせます。
        [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
        $files = @(& git -C $repositoryRoot -c core.quotepath=false ls-files --cached --others --exclude-standard --deduplicate -- $targetDirectories)
    } finally {
        [Console]::OutputEncoding = $previousEncoding
    }
    if ($LASTEXITCODE -ne 0) { throw 'Git から作業ファイル一覧を取得できませんでした。' }
    $files | Where-Object {
        -not [string]::IsNullOrWhiteSpace($_) -and $_ -notmatch '^src/api/' -and
        (Test-Path -LiteralPath (Join-Path $repositoryRoot $_) -PathType Leaf)
    }
}

<#
.SYNOPSIS
ファイルの拡張子から、集計するソース言語を判定します。
.PARAMETER Path
判定対象のファイルのパス。拡張子の大文字と小文字は区別しません。
.OUTPUTS
System.String
言語名。対応していない拡張子の場合はnullを返します。
#>
function Get-SourceLanguage([string]$Path) {
    switch ([IO.Path]::GetExtension($Path).ToLowerInvariant()) {
        '.cs' { 'C#' }
        { $_ -in '.ts', '.tsx', '.mts', '.cts' } { 'TypeScript' }
        { $_ -in '.js', '.jsx', '.mjs', '.cjs' } { 'JavaScript' }
        '.razor' { 'Razor' }
        '.html' { 'HTML' }
        '.css' { 'CSS' }
        '.ps1' { 'PowerShell' }
        default { $null }
    }
}

<#
.SYNOPSIS
ファイルの本文を物理行に分けて読み込みます。
.PARAMETER Path
読み込むファイルのフルパス。
.OUTPUTS
System.String
CRLF、LFまたはCRで区切った行を先頭から返します。末尾の改行の後には行を追加せず、
空のファイルでは何も返しません。
#>
function Read-PhysicalLines([string]$Path) {
    $content = [IO.File]::ReadAllText($Path)
    if ($content.Length -eq 0) { return }
    $lines = [regex]::Split($content, "\r\n|\n|\r")
    if ($content.EndsWith("`n") -or $content.EndsWith("`r")) { $lines = $lines[0..($lines.Length - 2)] }
    $lines
}

<#
.SYNOPSIS
数値の列がすべて0の集計行を作ります。
.PARAMETER Scope
集計行の領域。
.PARAMETER Language
集計行の言語。
.OUTPUTS
System.Management.Automation.PSCustomObject
Scope、Languageと数値の列を持つ集計行。
#>
function New-CountRow([string]$Scope, [string]$Language) {
    $row = [ordered]@{ Scope = $Scope; Language = $Language }
    foreach ($column in $countColumns) { $row[$column] = 0 }
    [pscustomobject]$row
}

<#
.SYNOPSIS
1ファイル分の行の分類を集計行に加えます。
.PARAMETER Row
加算先の集計行。ファイル数、総行数と種類ごとの行数を更新します。
.PARAMETER Kinds
ファイルの各行の分類(Code、CommentまたはBlank)。行のないファイルでは空にします。
#>
function Add-FileCounts([pscustomobject]$Row, [string[]]$Kinds) {
    $Row.Files++
    foreach ($kind in $Kinds) {
        $Row.TotalLines++
        if ($kind -eq 'Blank') { $Row.BlankLines++ }
        elseif ($kind -eq 'Comment') { $Row.CommentLines++ }
        else { $Row.Steps++ }
    }
}

$counts = [Collections.Generic.Dictionary[string, object]]::new([StringComparer]::Ordinal)
foreach ($relativePath in Get-SourceFiles) {
    $language = Get-SourceLanguage $relativePath
    if ($null -eq $language) { continue }
    $scope = ($relativePath -split '[\\/]')[0]
    $key = "$scope`0$language"
    if (-not $counts.ContainsKey($key)) { $counts[$key] = New-CountRow $scope $language }
    $lines = Read-PhysicalLines (Join-Path $repositoryRoot $relativePath)
    Add-FileCounts $counts[$key] (Get-LineKinds $lines $language)
}

$rows = @($counts.Values | Sort-Object @{Expression={ $targetDirectories.IndexOf($_.Scope) }}, @{Expression={ $_.Language }})
$total = New-CountRow 'Total' 'All'
foreach ($row in $rows) {
    foreach ($column in $countColumns) { $total.$column += $row.$column }
}
$result = @($rows) + $total
if ($AsObject) { $result; exit }
$result | Format-Table -AutoSize | Out-String | Write-Host
