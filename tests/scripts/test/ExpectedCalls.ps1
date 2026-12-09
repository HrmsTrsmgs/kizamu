# 代役のCLI・HTTPが期待した順序と引数で呼ばれたか照合し、次の応答を返す。
$expectedCalls = [Collections.Generic.Queue[object]]::new()

function Expect-Call([string]$Command, $Result, [int]$ExitCode = 0) {
    $expectedCalls.Enqueue(@{ Command = $Command; Result = $Result; ExitCode = $ExitCode })
}

function Complete-Call([string]$Command) {
    if ($expectedCalls.Count -eq 0) { throw "予期しない呼び出し: $Command" }
    $call = $expectedCalls.Dequeue()
    if ($call.Command -cne $Command) { throw "呼び出し順序または引数が異なります。期待: $($call.Command) / 実際: $Command" }
    $global:LASTEXITCODE = $call.ExitCode
    if ($null -ne $call.Result) { $call.Result }
}

function Assert-ExpectedCallsCompleted {
    if ($expectedCalls.Count -ne 0) { throw "未実行の呼び出しがあります: $($expectedCalls.Peek().Command)" }
}
