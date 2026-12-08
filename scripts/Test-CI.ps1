#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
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
