<#
.SYNOPSIS
検証用のReact・Node APIコンテナを起動し、画面の配信とAPI中継を確認します。
.OUTPUTS
System.Object
ビルド出力、失敗時のコンテナログなどの診断。
.NOTES
Dockerが利用可能な環境（WindowsではWSL Ubuntu）が前提です。確認専用のネットワーク・コンテナ・イメージを使用し、成否にかかわらず、正常に作成またはビルドできた検証専用資源の削除を試みます。削除の成否は検証しません。
#>
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$isWindowsHost = [System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform([System.Runtime.InteropServices.OSPlatform]::Windows)
. (Join-Path $PSScriptRoot 'Docker.ps1')
$dockerHost = New-DockerHost -Distribution 'Ubuntu' -IsWindowsHost $isWindowsHost
$dockerRoot = Resolve-DockerPath -DockerHost $dockerHost -Path $root -FailureMessage 'WSL Ubuntuのパスを取得できませんでした。' -RequirePath

$id = [guid]::NewGuid().ToString('N')
$network = "kizamu-test-$id"
$backendImage = "kizamu-test-backend:$id"
$frontendImage = "kizamu-test-frontend:$id"
$backend = "kizamu-test-backend-$id"
$frontend = "kizamu-test-frontend-$id"
$networkCreated = $false
$backendImageBuilt = $false
$frontendImageBuilt = $false
$backendCreated = $false
$frontendCreated = $false

try {
    Invoke-DockerCommand $dockerHost @('build', '-f', "$dockerRoot/src/backends/node/Dockerfile", '-t', $backendImage, $dockerRoot)
    if ($LASTEXITCODE -ne 0) { throw 'Node APIイメージのビルドに失敗しました。' }
    $backendImageBuilt = $true

    Invoke-DockerCommand $dockerHost @('build', '-f', "$dockerRoot/src/frontends/typescript/react/Dockerfile", '-t', $frontendImage, $dockerRoot)
    if ($LASTEXITCODE -ne 0) { throw 'Reactイメージのビルドに失敗しました。' }
    $frontendImageBuilt = $true

    Invoke-DockerCommand $dockerHost @('network', 'create', $network) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw '検証用ネットワークを作成できませんでした。' }
    $networkCreated = $true

    Invoke-DockerCommand $dockerHost @(
        'create', '--name', $backend, '--network', $network, '--network-alias', 'backend',
        '-e', 'HOST=0.0.0.0', '-e', 'PORT=5213', $backendImage
    ) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Node APIコンテナを作成できませんでした。' }
    $backendCreated = $true
    Invoke-DockerCommand $dockerHost @('start', $backend) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Node APIコンテナを起動できませんでした。' }

    Invoke-DockerCommand $dockerHost @(
        'create', '--name', $frontend, '--network', $network, '-p', '127.0.0.1::3000',
        '-e', 'PORT=3000', '-e', 'API_BASE_URL=http://backend:5213', $frontendImage
    ) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Reactコンテナを作成できませんでした。' }
    $frontendCreated = $true
    Invoke-DockerCommand $dockerHost @('start', $frontend) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Reactコンテナを起動できませんでした。' }

    $binding = Invoke-DockerCommand $dockerHost @('port', $frontend, '3000/tcp')
    if ($LASTEXITCODE -ne 0 -or $binding -notmatch '^127\.0\.0\.1:(\d+)$') { throw "Reactの公開ポートを取得できませんでした: $binding" }
    $url = "http://127.0.0.1:$($Matches[1])"
    $health = $null
    for ($attempt = 0; $attempt -lt 60; $attempt++) {
        try {
            $health = Invoke-WebRequest -Uri "$url/api/health" -UseBasicParsing -TimeoutSec 1
            break
        } catch {
            Start-Sleep -Milliseconds 500
        }
    }
    if ($null -eq $health) { throw 'ReactからNode APIへの中継が応答しませんでした。' }
    if ($health.StatusCode -ne [int][System.Net.HttpStatusCode]::OK -or $health.Headers['Content-Type'] -notmatch 'application/json' -or ($health.Content | ConvertFrom-Json).status -ne 'ok') {
        throw '中継された正常性確認の応答が不正です。'
    }

    $page = Invoke-WebRequest -Uri "$url/" -UseBasicParsing -TimeoutSec 5
    if ($page.StatusCode -ne [int][System.Net.HttpStatusCode]::OK -or $page.Headers['Content-Type'] -notmatch 'text/html' -or $page.Content -notmatch '<title>Kizamu</title>') {
        throw 'Reactの画面が配信されませんでした。'
    }
    if ($page.Content -notmatch '<script[^>]+src="(/assets/[^"]+)"') { throw '画面にReactのJavaScriptの参照がありません。' }
    $script = Invoke-WebRequest -Uri ([uri]::new([uri]"$url/", $Matches[1])) -UseBasicParsing -TimeoutSec 5
    if ($script.StatusCode -ne [int][System.Net.HttpStatusCode]::OK -or $script.Headers['Content-Type'] -notmatch 'javascript' -or -not $script.Content) {
        throw 'ReactのJavaScriptが配信されませんでした。'
    }
    Write-Host 'Reactの画面とNode APIへの中継を確認しました。'
} catch {
    if ($frontendCreated) { Invoke-DockerCommand $dockerHost @('logs', $frontend) }
    if ($backendCreated) { Invoke-DockerCommand $dockerHost @('logs', $backend) }
    throw
} finally {
    if ($frontendCreated) { Invoke-DockerCommand $dockerHost @('rm', '-f', $frontend) | Out-Null }
    if ($backendCreated) { Invoke-DockerCommand $dockerHost @('rm', '-f', $backend) | Out-Null }
    if ($networkCreated) { Invoke-DockerCommand $dockerHost @('network', 'rm', $network) | Out-Null }
    if ($frontendImageBuilt) { Invoke-DockerCommand $dockerHost @('image', 'rm', $frontendImage) | Out-Null }
    if ($backendImageBuilt) { Invoke-DockerCommand $dockerHost @('image', 'rm', $backendImage) | Out-Null }
}
