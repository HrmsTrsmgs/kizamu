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

# 正常なJSONデータと、一時ファイルの置き場所・UTF-8表現を照合する前提を用意する。
function New-TemporaryJsonFixture {
    @{
        SampleData = @{ label = 'sample' }
        SampleDepth = 10
        NestedData = New-NestedJsonData 15
        Encoding = [Text.UTF8Encoding]::new($false, $true)
        Parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    }
}

function New-TemporaryJsonObservation {
    @{ Path = $null }
}

# 呼び出し元に届いた例外そのものを記録する。処理の出力はそのまま渡す。
function Invoke-CapturingFailure([hashtable]$Observed, [scriptblock]$Action) {
    $Observed.Failure = $null
    try {
        & $Action
    } catch {
        $Observed.Failure = $_.Exception
    }
}

function Assert-TemporaryFileRemoved([string]$FilePath) {
    if (-not $FilePath -or (Test-Path -LiteralPath $FilePath)) { throw '生成した一時JSONが使用後も残っています。' }
}

# JSON書き込みの途中までファイルを作り、同じ例外を返す代役で実行する。
function Invoke-WithFailingJsonWrite([scriptblock]$Test) {
    $observed = New-TemporaryJsonObservation
    $observed.ActionCalled = $false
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

function Test-WriteFailure([hashtable]$Fixture) {
    Invoke-WithFailingJsonWrite {
        param($Observed, [IO.IOException]$ExpectedFailure)

        Invoke-CapturingFailure $Observed {
            Invoke-WithTemporaryJson -Data $Fixture.SampleData -Depth $Fixture.SampleDepth -Action { $Observed.ActionCalled = $true }
        }
        if (-not [object]::ReferenceEquals($Observed.Failure, $ExpectedFailure) -or $Observed.ActionCalled) {
            throw 'JSON書き込みに失敗した場合の例外または後続処理が異なります。'
        }
        Assert-TemporaryFileRemoved $Observed.Path
    }
}

# 深度の境界を確認するデータの場合も、JSONの深度警告で他の観測を妨げないようにする。
function Invoke-WithJsonAtDepth([hashtable]$Fixture, [int]$Depth, [scriptblock]$Action) {
    $previousWarningPreference = $WarningPreference
    try {
        $WarningPreference = 'SilentlyContinue'
        Invoke-WithTemporaryJson -Data $Fixture.NestedData -Depth $Depth -Action $Action
    } finally {
        $WarningPreference = $previousWarningPreference
    }
}

function Test-TemporaryJsonPath([hashtable]$Fixture, [int]$Depth) {
    $observed = New-TemporaryJsonObservation
    Invoke-WithJsonAtDepth $Fixture $Depth {
        param([string]$JsonPath)

        $observed.Path = $JsonPath
        if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($JsonPath)) -ne $Fixture.Parent -or [IO.Path]::GetExtension($JsonPath) -cne '.json') {
            throw 'JSON用の一時パスではありません。'
        }
    }
    if (-not $observed.Path) { throw '一時JSONのパスが処理に渡されませんでした。' }
}

function Test-JsonContentsAtDepth([hashtable]$Fixture, [int]$Depth) {
    $expectedText = ($Fixture.NestedData | ConvertTo-Json -Depth $Depth -WarningAction SilentlyContinue) + [Environment]::NewLine
    $observed = New-TemporaryJsonObservation
    Invoke-WithJsonAtDepth $Fixture $Depth {
        param([string]$JsonPath)

        $observed.Path = $JsonPath
        $bytes = [IO.File]::ReadAllBytes($JsonPath)
        if ([Convert]::ToHexString($bytes) -cne [Convert]::ToHexString($Fixture.Encoding.GetBytes($expectedText))) {
            throw '指定した深度のBOMなしUTF-8 JSONと一致しません。'
        }
        $Fixture.Encoding.GetString($bytes) | ConvertFrom-Json | Out-Null
    }
    if (-not $observed.Path) { throw '一時JSONの内容を読み取る処理が呼ばれませんでした。' }
}

function Test-TemporaryJsonActionOutput([hashtable]$Fixture, [int]$Depth) {
    $output = @(Invoke-WithJsonAtDepth $Fixture $Depth {
        'first output'
        'second output'
    })
    if (($output -join ',') -cne 'first output,second output') { throw '処理の標準出力を保持していません。' }
}

function Test-TemporaryJsonRemovedAfterAction([hashtable]$Fixture, [int]$Depth) {
    $observed = New-TemporaryJsonObservation
    Invoke-WithJsonAtDepth $Fixture $Depth {
        param([string]$JsonPath)
        $observed.Path = $JsonPath
        if (-not (Test-Path -LiteralPath $JsonPath -PathType Leaf)) { throw '処理中に一時ファイルがありません。' }
    }
    Assert-TemporaryFileRemoved $observed.Path
}

function Test-ActionFailure([hashtable]$Fixture) {
    $observed = New-TemporaryJsonObservation
    $expectedFailure = [InvalidOperationException]::new('fixture action failure')
    Invoke-CapturingFailure $observed {
        Invoke-WithTemporaryJson -Data $Fixture.SampleData -Depth $Fixture.SampleDepth -Action {
            param([string]$JsonPath)
            $observed.Path = $JsonPath
            if (-not (Test-Path -LiteralPath $JsonPath)) { throw '処理中に一時ファイルがありません。' }
            throw $expectedFailure
        }
    }
    if (-not [object]::ReferenceEquals($observed.Failure, $expectedFailure)) { throw '処理から受け取った例外が保持されていません。' }
    Assert-TemporaryFileRemoved $observed.Path
}

function Test-AlreadyRemovedJson([hashtable]$Fixture, [string]$Sentinel) {
    $observed = New-TemporaryJsonObservation
    Invoke-WithTemporaryJson -Data $Fixture.SampleData -Depth $Fixture.SampleDepth -Action {
        param([string]$JsonPath)
        $observed.Path = $JsonPath
        [IO.File]::Delete($JsonPath)
    }
    Assert-TemporaryFileRemoved $observed.Path
    if ([IO.File]::ReadAllText($Sentinel) -cne 'untouched') { throw '別の一時ファイルに影響しました。' }
}

$sentinel = [IO.Path]::GetTempFileName()
try {
    [IO.File]::WriteAllText($sentinel, 'untouched')
    $fixture = New-TemporaryJsonFixture

    foreach ($depth in @(10, 20)) {
        Test-TemporaryJsonPath $fixture $depth
        Test-JsonContentsAtDepth $fixture $depth
        Test-TemporaryJsonActionOutput $fixture $depth
        Test-TemporaryJsonRemovedAfterAction $fixture $depth
    }
    Write-Output '深度10・20のJSONをBOMなしUTF-8で利用でき、処理の出力を保持してファイルを削除します。'

    Test-ActionFailure $fixture
    Test-WriteFailure $fixture
    Write-Output '処理と書き込みの失敗時には、例外を伝播して一時ファイルを削除します。'

    Test-AlreadyRemovedJson $fixture $sentinel
    Write-Output '利用側が削除済みのときも正常に完了し、別のファイルに影響しません。'
} finally {
    [IO.File]::Delete($sentinel)
}
