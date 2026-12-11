#Requires -Version 7.0
<#
.SYNOPSIS
KizamuのGitHub Project項目の検索用一覧を更新します。
.DESCRIPTION
ghでProjectの全項目を取得し、Kizamuの項目をJSONに保存します。
保存先のロックを取得してから読み取り、同時更新の順序を保ちます。
.PARAMETER OutputPath
一覧の保存先ファイル。親ディレクトリは事前に用意してください。
.EXAMPLE
./scripts/ai/Update-ProjectItems.ps1 -OutputPath <一覧の保存先>
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
$OutputEncoding = [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$destination = [IO.Path]::GetFullPath($OutputPath)
$directory = [IO.Path]::GetDirectoryName($destination)
if (-not [IO.Directory]::Exists($directory)) {
    throw '一覧の保存先ディレクトリが存在しません。'
}

$lockPath = $destination + '.lock'
try {
    $lock = [IO.File]::Open($lockPath, [IO.FileMode]::OpenOrCreate, [IO.FileAccess]::ReadWrite, [IO.FileShare]::None)
} catch {
    throw '一覧を更新中のため、後でもう一度実行してください。'
}

try {
    $retrievedAt = [DateTimeOffset]::UtcNow.ToString('O')
    $json = gh project item-list 1 --owner '@me' --limit 10000 --format json
    if ($LASTEXITCODE -ne 0) {
        throw 'GitHub Projectの取得に失敗しました。'
    }
    $project = $json | ConvertFrom-Json
    $items = @($project.items)
    if ($null -eq $project.totalCount -or $items.Count -ne $project.totalCount) {
        throw 'GitHub Projectの全項目を取得できませんでした。'
    }

    $repositoryFields = @($items | ForEach-Object { $_.PSObject.Properties } |
        Where-Object { $_.Name.EndsWith('象リポジトリ', [StringComparison]::Ordinal) } |
        Select-Object -ExpandProperty Name -Unique)
    if ($repositoryFields.Count -ne 1) {
        throw '対象リポジトリのフィールドを特定できませんでした。'
    }
    $repositoryField = $repositoryFields[0]
    $entries = @(
        $items | Where-Object { $_.$repositoryField -ceq 'kizamu' } | ForEach-Object {
            [ordered]@{
                title = $_.title
                status = $_.status
                type = $_.content.type
                issue = $_.content.number
                itemId = $_.id
            }
        }
    )
    if ($entries.Count -eq 0) {
        throw 'KizamuのProject項目を取得できませんでした。'
    }
    $index = [ordered]@{
        retrievedAt = $retrievedAt
        totalCount = $entries.Count
        items = $entries
    }
    $temporary = Join-Path $directory ('.' + [IO.Path]::GetFileName($destination) + '.' + [Guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [IO.File]::WriteAllText($temporary, ($index | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
        [IO.File]::Move($temporary, $destination, $true)
    } finally {
        if ([IO.File]::Exists($temporary)) {
            [IO.File]::Delete($temporary)
        }
    }
    Write-Output "KizamuのProject項目 $($entries.Count) 件を更新しました。"
} finally {
    $lock.Dispose()
}
