#Requires -Version 7.0

<#
.SYNOPSIS
CIと同じLint・ビルド・通常テスト・SQLite結合テストを実行します。
.OUTPUTS
System.Object
各検証コマンドの標準出力。
.NOTES
Node.js、npmの復元済み依存関係、.NET SDKが利用可能な環境が必要です。呼び出し元の作業場所によらず、このリポジトリを検証します。失敗時は後続の検証を行わず、成否にかかわらず呼び出し元の作業場所は変わりません。
#>
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw '.NETツールの復元に失敗しました。' }
    ./scripts/Generate-ApiContracts.ps1
    npm run lint
    if ($LASTEXITCODE -ne 0) { throw 'npm lintに失敗しました。' }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'npm buildに失敗しました。' }
    npm test
    if ($LASTEXITCODE -ne 0) { throw 'npm testに失敗しました。' }
    npm run test:integration
    if ($LASTEXITCODE -ne 0) { throw 'Nodeの結合テストに失敗しました。' }
    dotnet test --solution Kizamu.Blazor.slnx --configuration Release --filter-not-trait "Category=Integration"
    if ($LASTEXITCODE -ne 0) { throw '.NETのビルド・テストに失敗しました。' }
    dotnet test --project tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Infrastructure.Tests --configuration Release --no-build --no-restore --filter-trait "Category=Integration"
    if ($LASTEXITCODE -ne 0) { throw 'SQLiteの結合テストに失敗しました。' }
    dotnet test --project tests/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api.Tests --configuration Release --no-build --no-restore --filter-trait "Category=Integration"
    if ($LASTEXITCODE -ne 0) { throw 'APIの結合テストに失敗しました。' }
} finally {
    Pop-Location
}
