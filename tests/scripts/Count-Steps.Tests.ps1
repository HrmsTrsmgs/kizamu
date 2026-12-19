#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$counterCommand = 'scripts/Count-Steps.ps1'
$testRoot = Join-Path ([IO.Path]::GetFullPath([IO.Path]::GetTempPath())) "kizamu-count-steps-$([guid]::NewGuid().ToString('N'))"

<#
.SYNOPSIS
追跡中のファイルは、インデックスではなく現在の作業ツリーの本文を集計することを検証します。
#>
function Test-CountsWorkingContentsOfTrackedFiles {
    $scriptPath = ArrangeForTest-CountsWorkingContentsOfTrackedFiles `
        -IndexedContent 'class PreviousGreeting { }' -WorkingContent "// Greeting`nclass Greeting { }"

    $actual = & $scriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,2,0,1,1
Total,All,1,2,0,1,1
'@
    Write-Output '追跡中のファイルは作業ツリーの現在の本文を集計します。'
}

<#
.SYNOPSIS
インデックスの内容と作業ツリーの内容が異なる追跡ファイル src/Greeting.cs を用意します。
.PARAMETER IndexedContent
インデックスに登録する本文。
.PARAMETER WorkingContent
作業ツリーに残す現在の本文。
.OUTPUTS
System.String
一時リポジトリ内の行数集計スクリプトのパス。
#>
function ArrangeForTest-CountsWorkingContentsOfTrackedFiles([string]$IndexedContent, [string]$WorkingContent) {
    $repository = Arrange-CounterRepository @{ 'src/Greeting.cs' = $IndexedContent }
    Arrange-TrackedFile $repository.Root 'src/Greeting.cs'
    Arrange-SourceFiles $repository.Root @{ 'src/Greeting.cs' = $WorkingContent }
    $repository.ScriptPath
}

<#
.SYNOPSIS
追跡中でも作業ツリーから削除したファイルは集計しないことを検証します。
#>
function Test-ExcludesDeletedFiles {
    $scriptPath = ArrangeForTest-ExcludesDeletedFiles -DeletedFile 'src/Deleted.cs'

    $actual = & $scriptPath -AsObject

    Assert-Report $actual 'Total,All,0,0,0,0,0'
    Write-Output '作業ツリーから削除したファイルは集計しません。'
}

<#
.SYNOPSIS
インデックスに登録した後で作業ツリーから削除したファイルを用意します。
.PARAMETER DeletedFile
削除するファイルの相対パス。
.OUTPUTS
System.String
一時リポジトリ内の行数集計スクリプトのパス。
#>
function ArrangeForTest-ExcludesDeletedFiles([string]$DeletedFile) {
    $repository = Arrange-CounterRepository @{ $DeletedFile = 'class Deleted { }' }
    Arrange-TrackedFile $repository.Root $DeletedFile
    Remove-Item -LiteralPath (Join-Path $repository.Root $DeletedFile)
    $repository.ScriptPath
}

<#
.SYNOPSIS
Gitの無視対象にした未追跡ファイルは集計しないことを検証します。
#>
function Test-ExcludesIgnoredFiles {
    $scriptPath = ArrangeForTest-ExcludesIgnoredFiles -IgnoredFile 'src/Ignored.cs'

    $actual = & $scriptPath -AsObject

    Assert-Report $actual 'Total,All,0,0,0,0,0'
    Write-Output 'Gitの無視対象は集計しません。'
}

<#
.SYNOPSIS
Gitの無視対象に指定した未追跡ファイルを用意します。
.PARAMETER IgnoredFile
作成して無視対象に追加するファイルの相対パス。
.OUTPUTS
System.String
一時リポジトリ内の行数集計スクリプトのパス。
#>
function ArrangeForTest-ExcludesIgnoredFiles([string]$IgnoredFile) {
    $repository = Arrange-CounterRepository @{ $IgnoredFile = 'class Ignored { }' }
    Add-Content -LiteralPath (Join-Path $repository.Root '.gitignore') -Value "/$IgnoredFile"
    $repository.ScriptPath
}

<#
.SYNOPSIS
src/api配下の生成ファイルは、追跡中でも集計しないことを検証します。
#>
function Test-ExcludesGeneratedApiFiles {
    $scriptPath = ArrangeForTest-ExcludesGeneratedApiFiles -GeneratedFile 'src/api/typescript/Generated.ts'

    $actual = & $scriptPath -AsObject

    Assert-Report $actual 'Total,All,0,0,0,0,0'
    Write-Output 'src/api配下の生成ファイルは集計しません。'
}

<#
.SYNOPSIS
追跡中の生成ファイルを用意します。
.PARAMETER GeneratedFile
作成してインデックスに登録するファイルの相対パス。
.OUTPUTS
System.String
一時リポジトリ内の行数集計スクリプトのパス。
#>
function ArrangeForTest-ExcludesGeneratedApiFiles([string]$GeneratedFile) {
    $repository = Arrange-CounterRepository @{ $GeneratedFile = 'export const generated = true;' }
    Arrange-TrackedFile $repository.Root $GeneratedFile
    $repository.ScriptPath
}

<#
.SYNOPSIS
対応していない拡張子のファイルは集計しないことを検証します。
#>
function Test-ExcludesUnsupportedExtensions {
    $repository = Arrange-CounterRepository @{ 'src/readme.md' = '# Readme' }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual 'Total,All,0,0,0,0,0'
    Write-Output '対応していない拡張子は集計しません。'
}

<#
.SYNOPSIS
src、tests、scriptsの外にあるファイルは集計しないことを検証します。
#>
function Test-ExcludesFilesOutsideTargetDirectories {
    $repository = Arrange-CounterRepository @{ 'docs/Outside.cs' = 'class Outside { }' }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual 'Total,All,0,0,0,0,0'
    Write-Output 'src、tests、scriptsの外は集計しません。'
}

<#
.SYNOPSIS
TypeScriptの各拡張子をTypeScriptとして集計することを検証します。
#>
function Test-ClassifiesTypeScriptExtensions {
    $repository = Arrange-CounterRepository @{
        'src/view.tsx' = 'export {};'
        'src/module.mts' = 'export {};'
        'src/common.cts' = 'export {};'
    }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,3,3,0,0,3
Total,All,3,3,0,0,3
'@
    Write-Output '.tsx、.mts、.ctsはTypeScriptです。'
}

<#
.SYNOPSIS
JavaScriptの各拡張子をJavaScriptとして集計することを検証します。
#>
function Test-ClassifiesJavaScriptExtensions {
    $repository = Arrange-CounterRepository @{
        'src/script.js' = 'run();'
        'src/view.jsx' = 'run();'
        'src/module.mjs' = 'run();'
        'src/common.cjs' = 'run();'
    }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,JavaScript,4,4,0,0,4
Total,All,4,4,0,0,4
'@
    Write-Output '.js、.jsx、.mjs、.cjsはJavaScriptです。'
}

<#
.SYNOPSIS
CSSの拡張子をCSSとして集計することを検証します。
#>
function Test-ClassifiesCssExtension {
    $repository = Arrange-CounterRepository @{ 'src/site.css' = 'a { }' }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,CSS,1,1,0,0,1
Total,All,1,1,0,0,1
'@
    Write-Output '.cssはCSSです。'
}

<#
.SYNOPSIS
拡張子の大文字と小文字を区別せず言語を判定することを検証します。
#>
function Test-ClassifiesUppercaseExtension {
    $repository = Arrange-CounterRepository @{ 'src/Upper.CS' = 'class Upper { }' }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,1,0,0,1
Total,All,1,1,0,0,1
'@
    Write-Output '拡張子の大文字と小文字は区別しません。'
}

<#
.SYNOPSIS
空のファイルは行を持たないファイルとして数えることを検証します。
#>
function Test-CountsEmptyFileWithoutLines {
    $repository = Arrange-CounterRepository @{ 'src/Empty.cs' = '' }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,0,0,0,0
Total,All,1,0,0,0,0
'@
    Write-Output '空ファイルはFilesに数え、行数は0です。'
}

<#
.SYNOPSIS
CRだけの改行でも物理行を区切り、末尾の改行の後に行を追加しないことを検証します。
#>
function Test-SplitsLinesAtCarriageReturns {
    $repository = Arrange-CounterRepository @{ 'src/site.css' = "a { }`r`r" }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,CSS,1,2,1,0,1
Total,All,1,2,1,0,1
'@
    Write-Output 'CR改行で物理行を区切ります。'
}

<#
.SYNOPSIS
改行だけのファイルは一つの空行であることを検証します。
#>
function Test-CountsSingleNewlineAsOneBlankLine {
    $repository = Arrange-CounterRepository @{ 'scripts/Empty.ps1' = "`n" }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
scripts,PowerShell,1,1,1,0,0
Total,All,1,1,1,0,0
'@
    Write-Output '改行だけのファイルは空行1行です。'
}

<#
.SYNOPSIS
C#の行コメントとブロックコメントはコメント行であり、コード行と区別することを検証します。
#>
function Test-ClassifiesCSharpCommentLines {
    $repository = Arrange-CounterRepository @{
        'src/Greeting.cs' = @(
            '// Greeting'
            '/* Description'
            ' */'
            'class Greeting { }'
        ) -join "`r`n"
    }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,4,0,3,1
Total,All,1,4,0,3,1
'@
    Write-Output 'C#のコメント行とコード行を分類します。'
}

<#
.SYNOPSIS
空白だけの行は空行であることを検証します。
#>
function Test-CountsWhitespaceOnlyLineAsBlank {
    $repository = Arrange-CounterRepository @{ 'src/Blank.cs' = '   ' }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,1,1,0,0
Total,All,1,1,1,0,0
'@
    Write-Output '空白だけの行は空行です。'
}

<#
.SYNOPSIS
行末コメント付きのコードは1ステップであることを検証します。
#>
function Test-CountsCodeWithTrailingCommentAsOneStep {
    $repository = Arrange-CounterRepository @{ 'src/Sample.cs' = 'namespace Sample; // Inline comment' }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,1,0,0,1
Total,All,1,1,0,0,1
'@
    Write-Output '行末コメント付きのコードは1ステップです。'
}

<#
.SYNOPSIS
ブロックコメントの終了後にコードがある行はコードであることを検証します。
#>
function Test-CountsCodeAfterBlockCommentEnd {
    $repository = Arrange-CounterRepository @{ 'src/Value.cs' = @'
/* a
b */ int x = 1;
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,2,0,1,1
Total,All,1,2,0,1,1
'@
    Write-Output 'ブロックコメントの後にコードがある行はコードです。'
}

<#
.SYNOPSIS
C#の逐語的文字列では逆斜線が引用符をエスケープしないことを検証します。
#>
function Test-EndsCSharpVerbatimStringAfterBackslash {
    $repository = Arrange-CounterRepository @{ 'src/Path.cs' = @'
var p = @"\"; /*
int y;
*/
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,3,0,2,1
Total,All,1,3,0,2,1
'@
    Write-Output 'C#の逐語的文字列は逆斜線の直後の引用符で閉じます。'
}

<#
.SYNOPSIS
C#の複数行の生文字列内にあるコメント記号はコードであることを検証します。
#>
function Test-TreatsCommentMarkersInCSharpRawStringAsCode {
    $repository = Arrange-CounterRepository @{ 'src/Raw.cs' = @'
var s = """
    // inside
    """;
// after
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,4,0,1,3
Total,All,1,4,0,1,3
'@
    Write-Output 'C#の生文字列内のコメント記号は文字列の一部です。'
}

<#
.SYNOPSIS
C#の生文字列は開始と同じ長さの引用符だけで閉じることを検証します。
#>
function Test-ClosesCSharpRawStringWithSameQuoteCount {
    $repository = Arrange-CounterRepository @{ 'src/Raw.cs' = @'
var s = """"
    """
    // inside
    // still inside
    """";
// after
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,6,0,1,5
Total,All,1,6,0,1,5
'@
    Write-Output '4連引用符の生文字列内の3連引用符は文字列の一部です。'
}

<#
.SYNOPSIS
TypeScriptの文字列内にあるコメント記号はコードであることを検証します。
#>
function Test-TreatsCommentMarkersInTypeScriptStringsAsCode {
    $repository = Arrange-CounterRepository @{ 'tests/Greeting.test.ts' = @'
const text = "/*";
const url = "https://example.test";
// A comment
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
tests,TypeScript,1,3,0,1,2
Total,All,1,3,0,1,2
'@
    Write-Output 'TypeScriptの文字列内のコメント記号は文字列の一部です。'
}

<#
.SYNOPSIS
TypeScriptのエスケープした引用符では文字列が閉じないことを検証します。
#>
function Test-KeepsTypeScriptStringOpenAtEscapedQuote {
    $repository = Arrange-CounterRepository @{ 'src/quote.ts' = @'
const s = "\" /*";
const t = 1;
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,1,2,0,0,2
Total,All,1,2,0,0,2
'@
    Write-Output 'エスケープした引用符では文字列が閉じません。'
}

<#
.SYNOPSIS
TypeScriptの単一引用符文字列内にあるコメント記号はコードであることを検証します。
#>
function Test-TreatsCommentMarkerInTypeScriptSingleQuotedStringAsCode {
    $repository = Arrange-CounterRepository @{ 'src/quote.ts' = @'
const s = '/*';
const t = 1;
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,1,2,0,0,2
Total,All,1,2,0,0,2
'@
    Write-Output 'TypeScriptの単一引用符文字列内のコメント記号は文字列の一部です。'
}

<#
.SYNOPSIS
TypeScriptの複数行のテンプレートリテラル内にあるコメント記号はコードであることを検証します。
#>
function Test-TreatsCommentMarkersInTypeScriptTemplateAsCode {
    $repository = Arrange-CounterRepository @{ 'src/template.ts' = @'
const s = `
// inside
`;
// after
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,1,4,0,1,3
Total,All,1,4,0,1,3
'@
    Write-Output 'テンプレートリテラル内のコメント記号は文字列の一部です。'
}

<#
.SYNOPSIS
TypeScriptのエスケープしたバッククォートではテンプレートリテラルが閉じないことを検証します。
#>
function Test-KeepsTypeScriptTemplateOpenAtEscapedBacktick {
    $repository = Arrange-CounterRepository @{ 'src/template.ts' = @'
const s = `\`
// inside
`;
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,1,3,0,0,3
Total,All,1,3,0,0,3
'@
    Write-Output 'エスケープしたバッククォートではテンプレートリテラルが閉じません。'
}

<#
.SYNOPSIS
TypeScriptの正規表現リテラルの文字クラスにあるコメント開始記号はコードであり、続く行をコメントにしないことを検証します。
#>
function Test-TreatsCommentMarkerInTypeScriptRegexLiteralAsCode {
    $repository = Arrange-CounterRepository @{ 'src/separators.ts' = @'
const separators = /[/*]/;
const next = 1;
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,1,2,0,0,2
Total,All,1,2,0,0,2
'@
    Write-Output '正規表現リテラル内のコメント記号は正規表現の一部です。'
}

<#
.SYNOPSIS
TypeScriptの正規表現リテラルの文字クラス外でエスケープした/は終端ではなく、続く*をコメント開始にしないことを検証します。
#>
function Test-DoesNotEndTypeScriptRegexLiteralAtEscapedSlash {
    $repository = Arrange-CounterRepository @{ 'src/slashes.ts' = @'
const pattern = /\/*/;
const next = 1;
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,1,2,0,0,2
Total,All,1,2,0,0,2
'@
    Write-Output 'エスケープした/では正規表現リテラルが閉じません。'
}

<#
.SYNOPSIS
TypeScriptの=の直後のブロックコメントは、正規表現リテラルではなくコメントであることを検証します。
#>
function Test-TreatsBlockCommentAfterAssignmentInTypeScriptAsComment {
    $repository = Arrange-CounterRepository @{ 'src/ratio.ts' = @'
const ratio = /* a/b
の比 */
1;
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,TypeScript,1,3,0,1,2
Total,All,1,3,0,1,2
'@
    Write-Output '=の直後の/*はブロックコメントの開始です。'
}

<#
.SYNOPSIS
CSSの複数行のブロックコメントはコメント行であることを検証します。
#>
function Test-ClassifiesCssBlockCommentLines {
    $repository = Arrange-CounterRepository @{ 'src/site.css' = @'
/* a
*/
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,CSS,1,2,0,2,0
Total,All,1,2,0,2,0
'@
    Write-Output 'CSSのブロックコメントはコメントです。'
}

<#
.SYNOPSIS
CSSには行コメントがないため、//の後ろで始まるブロックコメントもコメントとして分類することを検証します。
#>
function Test-DoesNotStartLineCommentAtDoubleSlashInCss {
    $repository = Arrange-CounterRepository @{ 'src/site.css' = @'
.a { background: url(//example.com/a.png); } /* Background
image */
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,CSS,1,2,0,1,1
Total,All,1,2,0,1,1
'@
    Write-Output 'CSSの//は行コメントの開始ではありません。'
}

<#
.SYNOPSIS
HTMLの複数行コメントとマークアップの分類を検証します。
#>
function Test-ClassifiesHtmlCommentLines {
    $repository = Arrange-CounterRepository @{ 'src/Page.html' = @'
<!--
Page description
-->
<main>Greeting</main>
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,HTML,1,4,0,3,1
Total,All,1,4,0,3,1
'@
    Write-Output 'HTMLのコメントを分類します。'
}

<#
.SYNOPSIS
HTMLのタグの外にある引用符は文字列の開始ではないため、同じ行の後ろで始まるコメントも続く行までコメントとして分類することを検証します。
#>
function Test-DoesNotStartStringAtQuoteInHtmlText {
    $repository = Arrange-CounterRepository @{ 'src/Page.html' = @'
<p>It's here</p> <!-- note
for editors -->
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,HTML,1,2,0,1,1
Total,All,1,2,0,1,1
'@
    Write-Output 'HTMLの本文にある引用符は文字列の開始ではありません。'
}

<#
.SYNOPSIS
HTMLのタグ内の属性値にあるコメント開始記号はコードであり、続く行をコメントにしないことを検証します。
#>
function Test-TreatsCommentMarkerInHtmlAttributeValueAsCode {
    $repository = Arrange-CounterRepository @{ 'src/Page.html' = @'
<a title="<!-- x">link</a>
<p>next</p>
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,HTML,1,2,0,0,2
Total,All,1,2,0,0,2
'@
    Write-Output 'HTMLの属性値内のコメント開始記号は文字列の一部です。'
}

<#
.SYNOPSIS
引用符で囲んだHTMLの属性値が複数行にまたがる場合は、後の行にあるコメント開始記号も属性値の一部であり、続く行をコメントにしないことを検証します。
#>
function Test-TreatsCommentMarkerOnLaterLineOfMultilineHtmlAttributeValueAsCode {
    $repository = Arrange-CounterRepository @{ 'src/Page.html' = @'
<a title="first
second <!-- x">link</a>
<p>next</p>
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,HTML,1,3,0,0,3
Total,All,1,3,0,0,3
'@
    Write-Output 'HTMLの複数行の属性値は、後の行のコメント開始記号も文字列の一部です。'
}

<#
.SYNOPSIS
HTMLの属性値の中にある>はタグを閉じないため、その後ろのコメント開始記号も属性値の一部であることを検証します。
#>
function Test-DoesNotCloseHtmlTagAtGreaterThanInAttributeValue {
    $repository = Arrange-CounterRepository @{ 'src/Page.html' = @'
<a title="a> <!-- x">link</a>
<p>next</p>
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,HTML,1,2,0,0,2
Total,All,1,2,0,0,2
'@
    Write-Output 'HTMLの属性値内の>ではタグは閉じません。'
}

<#
.SYNOPSIS
複数行にまたがるHTMLのタグの途中にある空白だけの行も、空行であることを検証します。
#>
function Test-CountsWhitespaceOnlyLineInsideHtmlTagAsBlank {
    $repository = Arrange-CounterRepository @{
        'src/Page.html' = @(
            '<a'
            '   '
            'href="x">link</a>'
        ) -join "`n"
    }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,HTML,1,3,1,0,2
Total,All,1,3,1,0,2
'@
    Write-Output 'HTMLのタグの途中にある空白だけの行は空行です。'
}

<#
.SYNOPSIS
Razorの@*コメントとマークアップの分類を検証します。
#>
function Test-ClassifiesRazorCommentLines {
    $repository = Arrange-CounterRepository @{ 'src/View.razor' = @'
@*
View description
*@
<h1>Greeting</h1>
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,Razor,1,4,0,3,1
Total,All,1,4,0,3,1
'@
    Write-Output 'Razorの@*コメントを分類します。'
}

<#
.SYNOPSIS
Razor内のHTMLコメントはコメント行であることを検証します。
#>
function Test-ClassifiesHtmlCommentLinesInRazor {
    $repository = Arrange-CounterRepository @{ 'src/View.razor' = @'
<!--
View description
-->
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,Razor,1,3,0,3,0
Total,All,1,3,0,3,0
'@
    Write-Output 'RazorのHTMLコメントはコメントです。'
}

<#
.SYNOPSIS
PowerShellの行コメント、ブロックコメント、コードの分類を検証します。
#>
function Test-ClassifiesPowerShellCommentAndCodeLines {
    $repository = Arrange-CounterRepository @{
        'scripts/Greet.ps1' = @(
            '# Greeting'
            '<#'
            'Greeting description'
            '#>'
            "Write-Output 'hello'"
            ''
        ) -join "`n"
    }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
scripts,PowerShell,1,5,0,4,1
Total,All,1,5,0,4,1
'@
    Write-Output 'PowerShellのコメントを分類します。'
}

<#
.SYNOPSIS
PowerShellの文字列内にあるブロックコメント開始記号はコードであることを検証します。
#>
function Test-TreatsCommentMarkerInPowerShellStringAsCode {
    $repository = Arrange-CounterRepository @{ 'scripts/Marker.ps1' = @'
$x = '<#'
Write-Output 1
'@ }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
scripts,PowerShell,1,2,0,0,2
Total,All,1,2,0,0,2
'@
    Write-Output 'PowerShellの文字列内のコメント記号は文字列の一部です。'
}

<#
.SYNOPSIS
src・tests・scriptsと言語名の順の並び、末尾の合計行を検証します。
#>
function Test-ReportsRowsByScopeAndLanguageFollowedByTotal {
    $repository = Arrange-CounterRepository @{
        'scripts/run.ps1' = "# run`nWrite-Output 1"
        'tests/Tests.cs' = "`n// test"
        'src/app.ts' = 'export {};'
        'src/site.css' = "/* site */`na { }"
        'src/First.cs' = "// first`n`nclass First { }"
    }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,1,3,1,1,1
src,CSS,1,2,0,1,1
src,TypeScript,1,1,0,0,1
tests,C#,1,2,1,1,0
scripts,PowerShell,1,2,0,1,1
Total,All,5,10,2,4,4
'@
    Write-Output '領域と言語ごとの行と合計行を決まった順で返します。'
}

<#
.SYNOPSIS
同じ領域・言語の複数のファイルは、ファイル数と行数を1行に合算することを検証します。
#>
function Test-SumsFilesOfSameScopeAndLanguageIntoOneRow {
    $repository = Arrange-CounterRepository @{
        'src/First.cs' = "// first`n`nclass First { }"
        'src/Second.cs' = 'class Second { }'
    }

    $actual = & $repository.ScriptPath -AsObject

    Assert-Report $actual @'
src,C#,2,4,1,1,2
Total,All,2,4,1,1,2
'@
    Write-Output '同じ領域と言語のファイルは1行に合算します。'
}

<#
.SYNOPSIS
引数なしでは表を情報ストリームに表示し、成功ストリームに何も返さないことを検証します。
#>
function Test-DisplaysTableOnInformationStreamWithoutArguments {
    $repository = Arrange-CounterRepository @{ 'src/Greeting.cs' = 'class Greeting { }' }

    $output = @(& $repository.ScriptPath 6>&1)

    $success = @($output | Where-Object { $_ -isnot [Management.Automation.InformationRecord] })
    if ($success.Count -ne 0) { throw "成功ストリームに出力があります。`n$($success | Out-String)" }
    Assert-Table $output @'
Scope Language Files TotalLines BlankLines CommentLines Steps
src C# 1 1 0 0 1
Total All 1 1 0 0 1
'@
    Write-Output '引数なしでは集計表を情報ストリームに表示します。'
}

<#
.SYNOPSIS
Gitの作業ツリーではない場所で実行すると失敗することを検証します。
#>
function Test-FailsOutsideGitRepository {
    $scriptPath = Arrange-CounterDirectory

    $failure = Invoke-WithoutParentGitRepository {
        try {
            & $scriptPath -AsObject 2>$null
        } catch {
            $_.Exception.Message
        }
    }

    if ($failure -cne 'Git から作業ファイル一覧を取得できませんでした。') {
        throw "Git管理外の失敗内容が異なります: $failure"
    }
    Write-Output 'Git管理外では作業ファイル一覧を取得できず失敗します。'
}

<#
.SYNOPSIS
スクリプトを実行した後も、呼び出し元のコンソール出力の文字コードが変わらないことを検証します。
#>
function Test-KeepsCallerConsoleOutputEncoding {
    $repository = Arrange-CounterRepository @{ 'src/Greeting.cs' = 'class Greeting { }' }

    $encodingAfterRun = Invoke-WithConsoleOutputEncoding 'shift_jis' {
        $null = & $repository.ScriptPath -AsObject
        [Console]::OutputEncoding.WebName
    }

    if ($encodingAfterRun -cne 'shift_jis') { throw "呼び出し元の文字コードが変わりました: $encodingAfterRun" }
    Write-Output '実行しても呼び出し元のコンソール出力の文字コードは変わりません。'
}

<#
.SYNOPSIS
呼び出し側のコンソール出力の文字コードがUTF-8の場合に、日本語と空白を含む名前のファイルを集計することを検証します。
#>
function Test-CountsFilesWithNonAsciiNamesUnderUtf8Console {
    $repository = Arrange-CounterRepository @{ 'tests/あいさつ Greeting.test.ts' = 'export {};' }

    $actual = Invoke-WithConsoleOutputEncoding 'utf-8' { & $repository.ScriptPath -AsObject }

    Assert-Report $actual @'
tests,TypeScript,1,1,0,0,1
Total,All,1,1,0,0,1
'@
    Write-Output 'コンソール出力がUTF-8の場合に日本語と空白を含むファイル名を集計します。'
}

<#
.SYNOPSIS
呼び出し側のコンソール出力の文字コードがshift_jisでも、日本語と空白を含む名前のファイルを集計することを検証します。
#>
function Test-CountsFilesWithNonAsciiNamesUnderShiftJisConsole {
    $repository = Arrange-CounterRepository @{ 'tests/あいさつ Greeting.test.ts' = 'export {};' }

    $actual = Invoke-WithConsoleOutputEncoding 'shift_jis' { & $repository.ScriptPath -AsObject }

    Assert-Report $actual @'
tests,TypeScript,1,1,0,0,1
Total,All,1,1,0,0,1
'@
    Write-Output 'コンソール出力がshift_jisでも日本語と空白を含むファイル名を集計します。'
}

<#
.SYNOPSIS
行数レポートの行の内容と順序が期待どおりであることを検証します。
.PARAMETER Actual
-AsObjectで取得した行の配列。
.PARAMETER ExpectedRows
Scope,Language,Files,TotalLines,BlankLines,CommentLines,Stepsの順に値を並べたCSV行。
#>
function Assert-Report([object[]]$Actual, [string]$ExpectedRows) {
    $expected = (@('Scope,Language,Files,TotalLines,BlankLines,CommentLines,Steps') + ($ExpectedRows -split '\r?\n')) -join "`n"
    $report = ($Actual | ConvertTo-Csv -UseQuotes AsNeeded) -join "`n"
    if ($report -cne $expected) {
        throw "行数レポートが期待値と異なります。`n期待値:`n$expected`n実際:`n$report"
    }
}

<#
.SYNOPSIS
表示された表の見出しと行が、列の幅や装飾を除いて期待どおりの順に並ぶことを検証します。
.PARAMETER Information
情報ストリームから取得したレコード。
.PARAMETER ExpectedLines
区切り線と空行を除き、列を一つの空白で区切った期待する表。
#>
function Assert-Table([object[]]$Information, [string]$ExpectedLines) {
    $table = @(
        ($Information -join "`n") -replace '\x1b\[[0-9;]*m' -split '\r?\n' |
            ForEach-Object { $_.Trim() -replace '\s+', ' ' } |
            Where-Object { $_ -and $_ -notmatch '^[- ]+$' }
    ) -join "`n"
    $expected = $ExpectedLines -split '\r?\n' -join "`n"
    if ($table -cne $expected) {
        throw "表示された表が期待値と異なります。`n期待値:`n$expected`n実際:`n$table"
    }
}

<#
.SYNOPSIS
Gitで管理していない一時ディレクトリを作り、検証対象の行数集計スクリプトを配置します。
.OUTPUTS
System.String
配置した行数集計スクリプトのパス。呼び出しごとに独立したディレクトリになります。
#>
function Arrange-CounterDirectory {
    $scriptPath = Join-Path $testRoot ([guid]::NewGuid().ToString('N')) $counterCommand
    $null = [IO.Directory]::CreateDirectory((Split-Path $scriptPath))
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot "../../$counterCommand") -Destination $scriptPath
    $scriptPath
}

<#
.SYNOPSIS
指定したファイルを未追跡で持つ一時Gitリポジトリを作ります。
.PARAMETER Files
相対パスとファイル本文を対応させる表。
.OUTPUTS
System.Management.Automation.PSCustomObject
リポジトリのルート(Root)と、その中の行数集計スクリプトのパス(ScriptPath)。このスクリプト自身は集計対象になりません。
#>
function Arrange-CounterRepository([hashtable]$Files) {
    $scriptPath = Arrange-CounterDirectory
    $repositoryRoot = Split-Path (Split-Path $scriptPath)
    git -C $repositoryRoot init --quiet
    if ($LASTEXITCODE -ne 0) { throw 'テスト用のGitリポジトリを初期化できませんでした。' }
    [IO.File]::WriteAllText((Join-Path $repositoryRoot '.gitignore'), "/$counterCommand`n")
    Arrange-SourceFiles $repositoryRoot $Files
    [pscustomobject]@{ Root = $repositoryRoot; ScriptPath = $scriptPath }
}

<#
.SYNOPSIS
テスト用リポジトリの現在のファイル本文をインデックスに登録します。
.PARAMETER RepositoryRoot
Arrange-CounterRepositoryが返したルート。
.PARAMETER RelativePath
登録するファイルの相対パス。
#>
function Arrange-TrackedFile([string]$RepositoryRoot, [string]$RelativePath) {
    git -C $RepositoryRoot -c core.autocrlf=false add -- $RelativePath
    if ($LASTEXITCODE -ne 0) { throw 'テスト用の追跡ファイルをGitに登録できませんでした。' }
}

<#
.SYNOPSIS
指定された本文でテスト用リポジトリ内のファイルを作成・上書きします。
.PARAMETER RepositoryRoot
ファイルを作るテスト専用のルートディレクトリ。
.PARAMETER Files
相対パスとファイル本文を対応させる表。
#>
function Arrange-SourceFiles([string]$RepositoryRoot, [hashtable]$Files) {
    foreach ($file in $Files.GetEnumerator()) {
        $path = Join-Path $RepositoryRoot $file.Key
        $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path))
        [IO.File]::WriteAllText($path, $file.Value)
    }
}

<#
.SYNOPSIS
TEMPの上位にGitリポジトリがあっても見つからないように、Gitの探索範囲を限って検証処理を実行します。
.PARAMETER Test
テスト用の一時ディレクトリより上を探索しない状態で実行する検証処理。
.OUTPUTS
System.Object
テスト処理の出力。
.NOTES
検証終了時はGIT_CEILING_DIRECTORIESを変更前の値に戻します。
#>
function Invoke-WithoutParentGitRepository([scriptblock]$Test) {
    $previousCeiling = $env:GIT_CEILING_DIRECTORIES
    try {
        $env:GIT_CEILING_DIRECTORIES = $testRoot
        & $Test
    } finally {
        $env:GIT_CEILING_DIRECTORIES = $previousCeiling
    }
}

<#
.SYNOPSIS
コンソール出力の文字コードを指定した状態で検証処理を実行します。
.PARAMETER Name
検証処理の間だけ[Console]::OutputEncodingに設定する文字コードの名前。
.PARAMETER Test
指定した文字コードの状態で実行する検証処理。
.OUTPUTS
System.Object
テスト処理の出力。
.NOTES
検証終了時は成否にかかわらず文字コードを変更前の値に戻します。
#>
function Invoke-WithConsoleOutputEncoding([string]$Name, [scriptblock]$Test) {
    $previousEncoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.Encoding]::GetEncoding($Name)
        & $Test
    } finally {
        [Console]::OutputEncoding = $previousEncoding
    }
}

$null = [IO.Directory]::CreateDirectory($testRoot)
try {
    Test-CountsWorkingContentsOfTrackedFiles
    Test-ExcludesDeletedFiles
    Test-ExcludesIgnoredFiles
    Test-ExcludesGeneratedApiFiles
    Test-ExcludesUnsupportedExtensions
    Test-ExcludesFilesOutsideTargetDirectories
    Test-ClassifiesTypeScriptExtensions
    Test-ClassifiesJavaScriptExtensions
    Test-ClassifiesCssExtension
    Test-ClassifiesUppercaseExtension
    Test-CountsEmptyFileWithoutLines
    Test-SplitsLinesAtCarriageReturns
    Test-CountsSingleNewlineAsOneBlankLine
    Test-ClassifiesCSharpCommentLines
    Test-CountsWhitespaceOnlyLineAsBlank
    Test-CountsCodeWithTrailingCommentAsOneStep
    Test-CountsCodeAfterBlockCommentEnd
    Test-EndsCSharpVerbatimStringAfterBackslash
    Test-TreatsCommentMarkersInCSharpRawStringAsCode
    Test-ClosesCSharpRawStringWithSameQuoteCount
    Test-TreatsCommentMarkersInTypeScriptStringsAsCode
    Test-KeepsTypeScriptStringOpenAtEscapedQuote
    Test-TreatsCommentMarkerInTypeScriptSingleQuotedStringAsCode
    Test-TreatsCommentMarkersInTypeScriptTemplateAsCode
    Test-KeepsTypeScriptTemplateOpenAtEscapedBacktick
    Test-TreatsCommentMarkerInTypeScriptRegexLiteralAsCode
    Test-DoesNotEndTypeScriptRegexLiteralAtEscapedSlash
    Test-TreatsBlockCommentAfterAssignmentInTypeScriptAsComment
    Test-ClassifiesCssBlockCommentLines
    Test-DoesNotStartLineCommentAtDoubleSlashInCss
    Test-ClassifiesHtmlCommentLines
    Test-DoesNotStartStringAtQuoteInHtmlText
    Test-TreatsCommentMarkerInHtmlAttributeValueAsCode
    Test-TreatsCommentMarkerOnLaterLineOfMultilineHtmlAttributeValueAsCode
    Test-DoesNotCloseHtmlTagAtGreaterThanInAttributeValue
    Test-CountsWhitespaceOnlyLineInsideHtmlTagAsBlank
    Test-ClassifiesRazorCommentLines
    Test-ClassifiesHtmlCommentLinesInRazor
    Test-ClassifiesPowerShellCommentAndCodeLines
    Test-TreatsCommentMarkerInPowerShellStringAsCode
    Test-ReportsRowsByScopeAndLanguageFollowedByTotal
    Test-SumsFilesOfSameScopeAndLanguageIntoOneRow
    Test-DisplaysTableOnInformationStreamWithoutArguments
    Test-FailsOutsideGitRepository
    Test-KeepsCallerConsoleOutputEncoding
    Test-CountsFilesWithNonAsciiNamesUnderUtf8Console
    Test-CountsFilesWithNonAsciiNamesUnderShiftJisConsole
} finally {
    $repository = Get-Item -LiteralPath $testRoot
    $pathComparison = if ($IsWindows) {
        [StringComparison]::OrdinalIgnoreCase
    } else {
        [StringComparison]::Ordinal
    }
    if (
        -not [string]::Equals($repository.FullName, $testRoot, $pathComparison) -or
        ($repository.Attributes -band [IO.FileAttributes]::ReparsePoint)
    ) {
        throw '削除対象がテスト専用の一時ディレクトリであることを確認できませんでした。'
    }
    Remove-Item -LiteralPath $repository.FullName -Recurse -Force
}
