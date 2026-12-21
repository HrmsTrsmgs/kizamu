#Requires -Version 7.0

<#
.SYNOPSIS
Azure向けの配布イメージをビルドし、対象レジストリへ発行します。
.PARAMETER ImageTag
発行するイメージ全件に共通して付けるタグ。
.PARAMETER GoogleClientId
画面イメージのビルドに使用するGoogle OAuthクライアントID。必須です。
.PARAMETER ConfigPath
発行先のレジストリと配布先を定義するJSON構成ファイル。
.PARAMETER Distribution
WindowsでDockerを実行するWSLディストリビューション名。
.OUTPUTS
System.Object
Docker CLIの標準出力。
.NOTES
環境変数KIZAMU_ENVIRONMENT_NOTICEを画面イメージのビルドに渡します。未設定、空文字または空白のみの場合、注記は表示されません。
この呼び出し専用の認証領域を使用し、成功・失敗のどちらでも処理後に片付けます。
#>
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_][A-Za-z0-9_.-]{0,127}$')][string]$ImageTag,
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z0-9_.-]+\.apps\.googleusercontent\.com$')][string]$GoogleClientId,
    [string]$ConfigPath = (Join-Path $PSScriptRoot '../infra/azure/demo.json'),
    [string]$Distribution = 'Ubuntu'
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'azure/Common.ps1')
. (Join-Path $PSScriptRoot 'Docker.ps1')
$config = Read-AzureConfig $ConfigPath
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$dockerHost = New-DockerHost -Distribution $Distribution
$registry = Invoke-Az acr show --name $config.registryName --query loginServer -o tsv
$authDir = Join-Path ([IO.Path]::GetTempPath()) ('kizamu-acr-' + [guid]::NewGuid().ToString('N'))
$parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar)
if ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($authDir)) -ne $parent) { throw '認証用一時パスが不正です。' }
[void][IO.Directory]::CreateDirectory($authDir)

<#
.SYNOPSIS
発行処理専用のDocker設定を使って指定されたCLI操作を実行します。
.OUTPUTS
System.Object
Docker CLIの標準出力。
.NOTES
Docker CLIへは未宣言の引数列を順に渡します。CLIの終了コードが正常でなければ処理を中断します。
#>
function Invoke-PublishDocker {
    Invoke-DockerCommand $dockerHost (@('--config', $dockerAuthDir) + $args)
    if ($LASTEXITCODE -ne 0) { throw "Dockerが失敗しました: $($args[0])" }
}

try {
    $dockerRoot = Resolve-DockerPath -DockerHost $dockerHost -Path $root -FailureMessage 'WSLのビルドパスを取得できませんでした。'
    $dockerAuthDir = Resolve-DockerPath -DockerHost $dockerHost -Path $authDir -FailureMessage 'WSLの認証パスを取得できませんでした。'
    $token = Invoke-Az acr login --name $config.registryName --expose-token --query accessToken -o tsv
    $token | Invoke-DockerCommand $dockerHost @(
        '--config', $dockerAuthDir, 'login', $registry,
        '--username', '00000000-0000-0000-0000-000000000000', '--password-stdin'
    )
    if ($LASTEXITCODE -ne 0) { throw 'レジストリへのサインインに失敗しました。' }
    $token = $null
    $environmentNotice = $env:KIZAMU_ENVIRONMENT_NOTICE
    foreach ($image in (Get-AzureImageDefinitions)) {
        $target = "$registry/$($image.Repository):$ImageTag"
        $buildArguments = @('build', '--file', "$dockerRoot/$($image.Dockerfile)", '--tag', $target)
        if ($image.RequiresGoogleClientId) {
            $buildArguments += @('--build-arg', "GOOGLE_CLIENT_ID=$GoogleClientId")
        }
        if ($environmentNotice) {
            switch ($image.Key) {
                'blazor' {
                    $environmentNoticeJson = ConvertTo-Json -InputObject $environmentNotice
                    $buildArguments += @('--build-arg', "ENVIRONMENT_NOTICE_JSON=$environmentNoticeJson")
                }
                'react' {
                    $buildArguments += @('--build-arg', "VITE_ENVIRONMENT_NOTICE=$environmentNotice")
                }
            }
        }
        Invoke-PublishDocker @buildArguments $dockerRoot
        Invoke-PublishDocker push $target
    }
} finally {
    $token = $null
    if (Test-Path -LiteralPath $authDir) { Remove-Item -LiteralPath $authDir -Recurse -Force }
}
