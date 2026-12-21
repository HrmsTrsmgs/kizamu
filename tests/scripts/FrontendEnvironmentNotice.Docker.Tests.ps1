#Requires -Version 7.0

<#
.SYNOPSIS
フロントエンドの配布イメージをビルドし、設定した環境注記が最終成果物に含まれることを確認します。
.PARAMETER Distribution
WindowsでDockerを実行するWSLディストリビューション名。ネイティブ実行では使用しません。
.NOTES
ビルドに必要なDockerとネットワーク、ReactのJavaScriptを構文解析するためのNode.jsとnpm ciで復元した依存関係が前提です。今回の確認専用のローカルイメージと一時コンテナを使い、イメージを外部に発行せず、終了後に削除します。
#>
param([string]$Distribution = 'Ubuntu')

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../scripts/Docker.ps1')
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$dockerHost = New-DockerHost -Distribution $Distribution
$dockerRoot = Resolve-DockerPath -DockerHost $dockerHost -Path $root -FailureMessage 'Dockerのビルド元のパスを取得できませんでした。' -RequirePath

$notice = 'テスト用の注記 "確認"'
$noticeJson = ConvertTo-Json -InputObject $notice -Compress
$image = "kizamu-test-blazor-notice:$([guid]::NewGuid().ToString('N'))"
$imageBuilt = $false

try {
    Invoke-DockerCommand $dockerHost @(
        'build', '-f', "$dockerRoot/src/frontends/dotnet/blazor/Dockerfile", '-t', $image,
        '--build-arg', 'GOOGLE_CLIENT_ID=fixture.apps.googleusercontent.com',
        '--build-arg', "ENVIRONMENT_NOTICE_JSON=$noticeJson", $dockerRoot
    )
    if ($LASTEXITCODE -ne 0) { throw 'Blazorの検証用イメージのビルドに失敗しました。' }
    $imageBuilt = $true

    $json = Invoke-DockerCommand $dockerHost @(
        'run', '--rm', '--network', 'none', '--entrypoint', 'cat', $image, '/app/wwwroot/appsettings.json'
    )
    if ($LASTEXITCODE -ne 0) { throw 'Blazorの最終イメージに含まれるクライアント設定を取得できませんでした。' }
    $settings = ($json -join "`n") | ConvertFrom-Json
    if ($settings.EnvironmentNotice -cne $notice) {
        throw 'Blazorの最終イメージに設定した環境注記が文字どおり含まれていません。'
    }
    Write-Output 'Blazorの最終イメージのクライアント設定に指定した環境注記が含まれます。'
} finally {
    if ($imageBuilt) {
        Invoke-DockerCommand $dockerHost @('image', 'rm', $image) | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Blazorの検証用イメージを削除できませんでした。' }
    }
}

$reactImage = "kizamu-test-react-notice:$([guid]::NewGuid().ToString('N'))"
$reactImageBuilt = $false

try {
    Invoke-DockerCommand $dockerHost @(
        'build', '-f', "$dockerRoot/src/frontends/typescript/react/Dockerfile", '-t', $reactImage,
        '--build-arg', 'GOOGLE_CLIENT_ID=fixture.apps.googleusercontent.com',
        '--build-arg', "VITE_ENVIRONMENT_NOTICE=$notice", $dockerRoot
    )
    if ($LASTEXITCODE -ne 0) { throw 'Reactの検証用イメージのビルドに失敗しました。' }
    $reactImageBuilt = $true

    # 最終イメージ内のJavaScriptを、改行や文字コードに依存せず取り出すための処理です。
    $assetReader = @'
const fs = require('node:fs')
const path = require('node:path')
const assets = '/app/src/frontends/typescript/react/dist/assets'
const files = fs.readdirSync(assets, { recursive: true }).filter(file => file.endsWith('.js'))
for (const file of files) {
  console.log(fs.readFileSync(path.join(assets, file)).toString('base64'))
}
'@
    $assets = @($assetReader | Invoke-DockerCommand $dockerHost @(
        'run', '--rm', '--network', 'none', '-i', '--entrypoint', 'node', $reactImage, '-'
    ))
    if ($LASTEXITCODE -ne 0 -or $assets.Count -eq 0) {
        throw 'Reactの最終イメージからビルド済みJavaScriptを取得できませんでした。'
    }

    # JavaScriptの引用符・エスケープ表現ではなく、構文解析した文字列リテラルの値を比較します。
    $assetInspector = @'
try {
  const fs = require('node:fs')
  const ts = require('typescript')
  const expected = Buffer.from(process.argv[1], 'base64').toString('utf8')

  /**
   * Searches for a string literal whose decoded value equals the notice.
   * @param {import('typescript').Node} node - The syntax tree node to search, including its descendants.
   * @returns {true | undefined} True if a matching literal is found; otherwise undefined.
   */
  function containsNotice(node) {
    if (ts.isStringLiteralLike(node) && node.text === expected) return true
    return ts.forEachChild(node, containsNotice)
  }

  const assets = fs.readFileSync(0, 'utf8').trim().split(/\r?\n/)
  const containsExpectedNotice = assets.some(asset => {
    const source = Buffer.from(asset, 'base64').toString('utf8')
    const parsed = ts.createSourceFile('asset.js', source, ts.ScriptTarget.Latest, false, ts.ScriptKind.JS)
    return containsNotice(parsed)
  })
  if (!containsExpectedNotice) process.exitCode = 1
} catch (error) {
  console.error(error.message)
  process.exitCode = 2
}
'@
    $encodedNotice = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($notice))
    Push-Location $root
    try {
        $assets | node --eval $assetInspector $encodedNotice
        $inspectionExitCode = $LASTEXITCODE
    } finally {
        Pop-Location
    }
    if ($inspectionExitCode -eq 1) {
        throw 'Reactの最終イメージのJavaScriptに設定した環境注記が文字どおり含まれていません。'
    }
    if ($inspectionExitCode -ne 0) {
        throw 'ReactのJavaScriptの環境注記を検査できませんでした。'
    }
    Write-Output 'Reactの最終イメージのJavaScriptに指定した環境注記が含まれます。'
} finally {
    if ($reactImageBuilt) {
        Invoke-DockerCommand $dockerHost @('image', 'rm', $reactImage) | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Reactの検証用イメージを削除できませんでした。' }
    }
}
