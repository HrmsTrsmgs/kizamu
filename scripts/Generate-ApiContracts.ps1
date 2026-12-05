#Requires -Version 7.0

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
