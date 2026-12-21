#Requires -Version 7.0

<#
.SYNOPSIS
フロントエンドの配布イメージをビルドし、設定した環境注記が最終成果物に含まれることを確認します。
.PARAMETER Distribution
WindowsでDockerを実行するWSLディストリビューション名。ネイティブ実行では使用しません。
.NOTES
ビルドに必要なDockerとネットワークが利用できる環境が前提です。今回の確認専用のローカルイメージと一時コンテナを使い、イメージを外部に発行せず、終了後に削除します。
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
