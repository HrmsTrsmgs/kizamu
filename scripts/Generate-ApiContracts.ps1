#Requires -Version 7.0

<#
.SYNOPSIS
通信契約の定義から.NETとTypeScriptのDTOを生成します。
.OUTPUTS
System.Object
NSwagの生成処理の標準出力。
.NOTES
復元済みの.NETローカルツールNSwagが前提です。このリポジトリの設定に対応する、行末空白のないDTOファイルが生成されます。生成に失敗すると例外を通知し、成否にかかわらず呼び出し元の作業場所は変わりません。
#>

$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet tool run nswag run contracts/nswag.json
    if ($LASTEXITCODE -ne 0) { throw '通信用DTOの生成に失敗しました。' }

    $artifacts = @(
        'src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs'
        'src/api/typescript/apiContracts.d.ts'
    )
    foreach ($artifact in $artifacts) {
        $path = (Resolve-Path -LiteralPath $artifact).Path
        $source = [IO.File]::ReadAllText($path)
        [IO.File]::WriteAllText($path, ($source -replace '(?m)[ \t]+(?=\r?$)', ''))
    }
}
finally {
    Pop-Location
}
