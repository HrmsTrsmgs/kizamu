# 代役のCLI・HTTPが期待した順序と引数で呼ばれたか照合し、次の応答を返す。
$expectedCalls = [Collections.Generic.Queue[object]]::new()

<#
.SYNOPSIS
代役のCLI・HTTPに期待する呼び出しと応答・終了状態を、期待する順番で登録します。
.PARAMETER Command
コマンド名・引数を照合する期待文字列。
.PARAMETER Result
呼び出しに応答として返すテスト用データ。
.PARAMETER ExitCode
呼び出し後に反映する終了コード。省略時は0。
#>
function Expect-Call([string]$Command, $Result, [int]$ExitCode = 0) {
    $expectedCalls.Enqueue(@{ Command = $Command; Result = $Result; ExitCode = $ExitCode })
}

<#
.SYNOPSIS
代役への呼び出しが次に期待するコマンドと引数に一致することを確認し、登録済みの応答を返します。
.PARAMETER Command
代役が実際に受け取ったコマンド名と引数の照合文字列。
.OUTPUTS
System.Object
一致した期待値の応答。nullの場合は何も返しません。
.NOTES
期待外の呼び出しや順序・内容の不一致は例外とします。終了コードも登録した値へ設定します。
#>
function Complete-Call([string]$Command) {
    if ($expectedCalls.Count -eq 0) { throw "予期しない呼び出し: $Command" }
    $call = $expectedCalls.Dequeue()
    if ($call.Command -cne $Command) { throw "呼び出し順序または引数が異なります。期待: $($call.Command) / 実際: $Command" }
    $global:LASTEXITCODE = $call.ExitCode
    if ($null -ne $call.Result) { $call.Result }
}

<#
.SYNOPSIS
登録した期待呼び出しが全て実行されたことを確認します。
.NOTES
未実行の期待呼び出しが残っていれば、その先頭を例外として報告します。
#>
function Assert-ExpectedCallsCompleted {
    if ($expectedCalls.Count -ne 0) { throw "未実行の呼び出しがあります: $($expectedCalls.Peek().Command)" }
}
