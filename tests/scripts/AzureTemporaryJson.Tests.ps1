#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/azure/Common.ps1')

<#
.SYNOPSIS
JSON変換の深度差を確認するため、階層が深いデータを作成します。
.PARAMETER Levels
テストデータのchildの階層数。
.OUTPUTS
System.Collections.Hashtable
最深部に日本語のlabelを保持するネストされたデータ。
#>
function New-NestedJsonData([int]$Levels) {
    $data = @{ label = '日本語の値' }
    for ($level = 0; $level -lt $Levels; $level++) {
        $data = @{ child = $data }
    }
    $data
}

<#
.SYNOPSIS
正常なJSON、深度の境界を確認するデータ、照合条件をまとめて用意します。
.OUTPUTS
System.Collections.Hashtable
利用するデータ・変換深度・BOMなしのUTF-8エンコーディングと一時ディレクトリ。
#>
function New-TemporaryJsonFixture {
    @{
        SampleData = @{ label = 'sample' }
        SampleDepth = 10
        NestedData = New-NestedJsonData 15
        Encoding = [Text.UTF8Encoding]::new($false, $true)
        Parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
    }
}

<#
.SYNOPSIS
一時JSONを利用した処理の観測結果を独立して保持する領域を作ります。
.OUTPUTS
System.Collections.Hashtable
まだパスが記録されていない観測結果。
#>
function New-TemporaryJsonObservation {
    @{ Path = $null }
}

<#
.SYNOPSIS
指定された処理を実行し、呼び出し元に届いた例外そのものを観測します。
.PARAMETER Observed
今回の例外をFailureに記録する変更可能な観測領域。
.PARAMETER Action
実行中の例外を観測するテスト対象の処理。
.OUTPUTS
System.Object
Actionの出力をそのまま返します。
.NOTES
処理完了後のFailureには今回の例外が入り、例外がなければnullになります。
#>
function Invoke-CapturingFailure([hashtable]$Observed, [scriptblock]$Action) {
    $Observed.Failure = $null
    try {
        & $Action
    } catch {
        $Observed.Failure = $_.Exception
    }
}

<#
.SYNOPSIS
処理中の一時ファイルが使用後に残っていないことを確認します。
.PARAMETER FilePath
処理中に実際に取得した一時ファイルパス。
.NOTES
パスの観測がない、またはファイルが存在する場合は例外とします。
#>
function Assert-TemporaryFileRemoved([string]$FilePath) {
    if (-not $FilePath -or (Test-Path -LiteralPath $FilePath)) { throw '生成した一時JSONが使用後も残っています。' }
}

<#
.SYNOPSIS
一時JSONの書き込み時に例外が発生する状態を作り、検証処理を実行します。
.PARAMETER Test
書き込み先の観測領域と発生予定の例外を受け取るテスト処理。
.OUTPUTS
System.Object
テスト処理から返された出力。
.NOTES
検証処理の間だけ、書き込みが途中まで進んだ一時ファイルと指定済みの例外を再現します。他のケースのファイル書き込みには影響しません。
#>
function Invoke-WithFailingJsonWrite([scriptblock]$Test) {
    $observed = New-TemporaryJsonObservation
    $observed.ActionCalled = $false
    $expectedFailure = [IO.IOException]::new('fixture write failure')
    <#
    .SYNOPSIS
    失敗したJSON書き込みの代役として一時ファイルを途中まで作り、指定した例外を発生させます。
    .PARAMETER LiteralPath
    書き込み先として渡された一時ファイルパス。
    .PARAMETER Encoding
    JSONの書き込み時に指定された文字コード。書き込み失敗の再現には影響しません。
    #>
    function Invoke-FailingSetContent {
        param([string]$LiteralPath, [string]$Encoding)
        $observed.Path = $LiteralPath
        [IO.File]::WriteAllText($LiteralPath, 'partially written')
        throw $expectedFailure
    }
    Set-Alias -Name Set-Content -Value Invoke-FailingSetContent -Scope Local -Force
    & $Test $observed $expectedFailure
}

<#
.SYNOPSIS
JSON書き込みが失敗した場合の例外の保持、後続処理の抑制とファイルの削除を検証します。
.PARAMETER Fixture
正常なJSONデータと変換深度を保持するテスト前提。
.NOTES
検証結果が期待と異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
深度検証用のデータを指定の深度でJSON化し、その一時ファイルを使う処理を実行します。
.PARAMETER Fixture
変換深度の比較に使う階層の深いテストデータを保持する前提。
.PARAMETER Depth
確認するJSONの変換深度。
.PARAMETER Action
一時ファイルのパスを受け取る検証処理。
.OUTPUTS
System.Object
Actionから返された出力。
.NOTES
深度警告による他の観測への影響を抑え、成功・失敗後に元の警告設定を復元します。
#>
function Invoke-WithJsonAtDepth([hashtable]$Fixture, [int]$Depth, [scriptblock]$Action) {
    $previousWarningPreference = $WarningPreference
    try {
        $WarningPreference = 'SilentlyContinue'
        Invoke-WithTemporaryJson -Data $Fixture.NestedData -Depth $Depth -Action $Action
    } finally {
        $WarningPreference = $previousWarningPreference
    }
}

<#
.SYNOPSIS
処理へ渡された一時パスが、指定の一時ディレクトリにあるJSONファイルを表すことを検証します。
.PARAMETER Fixture
深度検証用データと期待する一時ディレクトリを保持するテスト前提。
.PARAMETER Depth
一時JSONの変換深度。
.NOTES
一時パスの通知や位置・拡張子が期待と異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
指定の変換深度で作成したJSONがBOMなしのUTF-8の期待バイト列になっていることを検証します。
.PARAMETER Fixture
照合するデータとエンコーディングを保持するテスト前提。
.PARAMETER Depth
データと期待JSONの両方に使う変換深度。
.NOTES
JSONの内容・文字コード・読み取りの実行が期待と異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
一時JSONを利用する処理の複数の出力が順番どおりに呼び出し元へ返ることを検証します。
.PARAMETER Fixture
深度検証用のデータを保持するテスト前提。
.PARAMETER Depth
一時JSONの変換深度。
.NOTES
出力が期待と異なる場合は例外とします。
#>
function Test-TemporaryJsonActionOutput([hashtable]$Fixture, [int]$Depth) {
    $output = @(Invoke-WithJsonAtDepth $Fixture $Depth {
        'first output'
        'second output'
    })
    if (($output -join ',') -cne 'first output,second output') { throw '処理の標準出力を保持していません。' }
}

<#
.SYNOPSIS
利用中に存在した一時JSONが処理の完了後に削除されることを検証します。
.PARAMETER Fixture
深度検証用のデータを保持するテスト前提。
.PARAMETER Depth
一時JSONの変換深度。
.NOTES
ファイルの生成・削除が期待と異なる場合は例外とします。
#>
function Test-TemporaryJsonRemovedAfterAction([hashtable]$Fixture, [int]$Depth) {
    $observed = New-TemporaryJsonObservation
    Invoke-WithJsonAtDepth $Fixture $Depth {
        param([string]$JsonPath)
        $observed.Path = $JsonPath
        if (-not (Test-Path -LiteralPath $JsonPath -PathType Leaf)) { throw '処理中に一時ファイルがありません。' }
    }
    Assert-TemporaryFileRemoved $observed.Path
}

<#
.SYNOPSIS
JSON利用処理の失敗時も、元の例外を保持して一時ファイルを削除することを検証します。
.PARAMETER Fixture
正常なJSONデータと変換深度を保持するテスト前提。
.NOTES
例外と片付けが期待と異なる場合は例外とします。
#>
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

<#
.SYNOPSIS
利用側が一時JSONを先に削除しても例外なく完了し、別のファイルを変更しないことを検証します。
.PARAMETER Fixture
正常なJSONデータと変換深度を保持するテスト前提。
.PARAMETER Sentinel
変更されないことを確認する別のテスト用ファイルパス。
.NOTES
処理後のファイルの状態が期待と異なる場合は例外とします。
#>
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
