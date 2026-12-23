#Requires -Version 7.0

<#
.SYNOPSIS
通信契約の定義から.NETとTypeScriptのDTOを生成します。
.PARAMETER DotNetOnly
TypeScriptのDTOを生成せず、.NETのDTOだけを生成します。
.OUTPUTS
System.Object
NSwagの生成処理の標準出力。
.NOTES
復元済みの.NETローカルツールNSwagが前提です。このリポジトリの設定に対応する、行末空白のないDTOファイルが生成されます。生成に失敗すると例外を通知し、成否にかかわらず呼び出し元の作業場所は変わりません。
#>

param([switch]$DotNetOnly)

$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $configurationPath = 'contracts/nswag.json'
    $temporaryConfiguration = $null
    try {
        if ($DotNetOnly) {
            $root = (Get-Location).Path
            $configuration = Get-Content -LiteralPath $configurationPath -Raw | ConvertFrom-Json -AsHashtable
            $configuration.documentGenerator.fromDocument.url = Join-Path $root 'contracts/openapi.yaml'
            $configuration.codeGenerators.openApiToCSharpClient.output = Join-Path $root 'src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs'
            $configuration.codeGenerators.Remove('openApiToTypeScriptClient')
            $temporaryConfiguration = [IO.Path]::GetTempFileName()
            $configuration | ConvertTo-Json -Depth 100 | Set-Content -LiteralPath $temporaryConfiguration -Encoding utf8NoBOM
            $configurationPath = $temporaryConfiguration
        }
        dotnet tool run nswag run $configurationPath
        if ($LASTEXITCODE -ne 0) { throw '通信用DTOの生成に失敗しました。' }
    }
    finally {
        if ($temporaryConfiguration) { Remove-Item -LiteralPath $temporaryConfiguration -Force }
    }

    $artifacts = @('src/api/dotnet/Kizamu.Api.Contracts/ApiContracts.g.cs')
    if (-not $DotNetOnly) { $artifacts += 'src/api/typescript/apiContracts.d.ts' }
    foreach ($artifact in $artifacts) {
        $path = (Resolve-Path -LiteralPath $artifact).Path
        $source = [IO.File]::ReadAllText($path)
        [IO.File]::WriteAllText($path, ($source -replace '(?m)[ \t]+(?=\r?$)', ''))
    }
}
finally {
    Pop-Location
}
