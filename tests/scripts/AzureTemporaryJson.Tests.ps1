#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/azure/Common.ps1')

function New-NestedJsonData([int]$Levels) {
    $data = @{ label = '日本語の値' }
    for ($level = 0; $level -lt $Levels; $level++) {
        $data = @{ child = $data }
    }
    $data
}

function Assert-TemporaryFileRemoved([string]$FilePath) {
    if (-not $FilePath -or (Test-Path -LiteralPath $FilePath)) { throw '生成した一時JSONが使用後も残っています。' }
}

# JSON書き込みの途中までファイルを作り、同じ例外を返す代役で実行する。
function Invoke-WithFailingJsonWrite([scriptblock]$Test) {
    $observed = @{ Path = $null; ActionCalled = $false }
    $expectedFailure = [IO.IOException]::new('fixture write failure')
    function Invoke-FailingSetContent {
        param([string]$LiteralPath, [string]$Encoding)
        $observed.Path = $LiteralPath
        [IO.File]::WriteAllText($LiteralPath, 'partially written')
        throw $expectedFailure
    }
    Set-Alias -Name Set-Content -Value Invoke-FailingSetContent -Scope Local -Force
    & $Test $observed $expectedFailure
}

function Test-WriteFailure {
    Invoke-WithFailingJsonWrite {
        param($Observed, [IO.IOException]$ExpectedFailure)

        $failure = $null
        try {
            Invoke-WithTemporaryJson -Data @{ label = 'sample' } -Depth 10 -Action { $Observed.ActionCalled = $true }
        } catch {
            $failure = $_.Exception
        }
        if (-not [object]::ReferenceEquals($failure, $ExpectedFailure) -or $Observed.ActionCalled) {
            throw 'JSON書き込みに失敗した場合の例外または後続処理が異なります。'
        }
        Assert-TemporaryFileRemoved $Observed.Path
    }
}

$sentinel = [IO.Path]::GetTempFileName()
try {
    [IO.File]::WriteAllText($sentinel, 'untouched')
    $data = New-NestedJsonData 15
    $encoding = [Text.UTF8Encoding]::new($false, $true)
    $parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)

    foreach ($depth in @(10, 20)) {
        $expectedText = ($data | ConvertTo-Json -Depth $depth -WarningAction SilentlyContinue) + [Environment]::NewLine
        $observed = @{ Path = $null }
        $previousWarningPreference = $WarningPreference
        try {
            $WarningPreference = 'SilentlyContinue'
            $output = @(Invoke-WithTemporaryJson -Data $data -Depth $depth -Action {
                param([string]$JsonPath)

                $observed.Path = $JsonPath
                if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($JsonPath)) -ne $parent -or [IO.Path]::GetExtension($JsonPath) -cne '.json') {
                    throw 'JSON用の一時パスではありません。'
                }
                $bytes = [IO.File]::ReadAllBytes($JsonPath)
                if ([Convert]::ToHexString($bytes) -cne [Convert]::ToHexString($encoding.GetBytes($expectedText))) {
                    throw '指定した深度のBOMなしUTF-8 JSONと一致しません。'
                }
                $encoding.GetString($bytes) | ConvertFrom-Json | Out-Null
                'first output'
                'second output'
            })
        } finally {
            $WarningPreference = $previousWarningPreference
        }
        if (($output -join ',') -cne 'first output,second output') { throw '処理の標準出力を保持していません。' }
        Assert-TemporaryFileRemoved $observed.Path
    }
    Write-Output '深度10・20のJSONをBOMなしUTF-8で利用でき、処理の出力を保持してファイルを削除します。'

    $observed = @{ Path = $null }
    $expectedFailure = [InvalidOperationException]::new('fixture action failure')
    $failure = $null
    try {
        Invoke-WithTemporaryJson -Data @{ label = 'sample' } -Depth 10 -Action {
            param([string]$JsonPath)
            $observed.Path = $JsonPath
            if (-not (Test-Path -LiteralPath $JsonPath)) { throw '処理中に一時ファイルがありません。' }
            throw $expectedFailure
        }
    } catch {
        $failure = $_.Exception
    }
    if (-not [object]::ReferenceEquals($failure, $expectedFailure)) { throw '処理から受け取った例外が保持されていません。' }
    Assert-TemporaryFileRemoved $observed.Path
    Test-WriteFailure
    Write-Output '処理と書き込みの失敗時には、例外を伝播して一時ファイルを削除します。'

    $observed = @{ Path = $null }
    Invoke-WithTemporaryJson -Data @{ label = 'sample' } -Depth 10 -Action {
        param([string]$JsonPath)
        $observed.Path = $JsonPath
        [IO.File]::Delete($JsonPath)
    }
    Assert-TemporaryFileRemoved $observed.Path
    if ([IO.File]::ReadAllText($sentinel) -cne 'untouched') { throw '別の一時ファイルに影響しました。' }
    Write-Output '利用側が削除済みのときも正常に完了し、別のファイルに影響しません。'
} finally {
    [IO.File]::Delete($sentinel)
}
