. (Join-Path $PSScriptRoot 'Wait-HealthEndpoint.ps1')

<#
.SYNOPSIS
手動確認で使用するローカルサーバーのベースURLを組み立てます。
.PARAMETER Port
サーバーを待ち受けさせるTCPポート番号。
.OUTPUTS
System.String
httpとlocalhostを使用するベースURL。
#>
function Get-CheckServerUri {
    param([int]$Port)

    "http://localhost:$Port"
}

<#
.SYNOPSIS
手動確認で起動する.NETサーバーの設定を用意します。
.PARAMETER Directory
ビルド・起動対象の.NETプロジェクトディレクトリ。
.PARAMETER Port
サーバーを待ち受けさせるTCPポート番号。
.PARAMETER Name
確認中の診断とログファイルを区別する名前。
.OUTPUTS
System.Collections.Hashtable
実行ファイル、作業ディレクトリ、ポート、ログ用の名前を含む、起動引数が未設定の起動設定。
#>
function New-DotnetCheckServer {
    param([string]$Directory, [int]$Port, [string]$Name)

    @{
        File = 'dotnet'
        Dir = $Directory
        Port = $Port
        Name = $Name
    }
}

<#
.SYNOPSIS
手動確認で共用するASP.NET Core APIの起動設定を用意します。
.PARAMETER Root
確認対象リポジトリのルートディレクトリ。
.PARAMETER Name
API起動の診断とログを区別する名前。
.OUTPUTS
System.Collections.Hashtable
ポート5213の.NET起動設定。
#>
function New-ApiCheckServer {
    param([string]$Root, [string]$Name)

    $directory = Join-Path $Root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
    New-DotnetCheckServer -Directory $directory -Port 5213 -Name $Name
}

<#
.SYNOPSIS
ビルド済み.NETサーバーの起動引数を解決します。
.PARAMETER Server
New-DotnetCheckServerが返すサーバー設定。
.NOTES
ServerのArgsに指定ポートのDevelopment環境で起動できる引数が設定されます。起動用DLLのパスを取得できない場合は例外を通知します。
#>
function Set-DotnetCheckServerArguments {
    param([hashtable]$Server)

    $dll = & dotnet msbuild $Server.Dir -nologo '-getProperty:TargetPath'
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($dll)) {
        throw "起動用DLLのパスを取得できませんでした。$($Server.Dir)"
    }

    $Server.Args = "`"$dll`" --urls $(Get-CheckServerUri $Server.Port) --environment Development"
}

<#
.SYNOPSIS
APIとフロントエンドに指定したポートに既存のTCP待ち受けがないことを確認します。
.PARAMETER ApiPort
業務APIの待ち受けに使うTCPポート番号。
.PARAMETER FrontendPort
フロントエンドの待ち受けに使うTCPポート番号。
.NOTES
いずれかに既存の待ち受けがある場合は例外を通知します。
#>
function Assert-CheckPortsAvailable {
    param([int]$ApiPort, [int]$FrontendPort)

    $ports = [System.Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port
    if ($ports -contains $ApiPort -or $ports -contains $FrontendPort) {
        throw "ポート${ApiPort}または${FrontendPort}が使用中です。既存のサーバーを停止してから実行してください。"
    }
}

<#
.SYNOPSIS
標準出力と標準エラーをログに保存しながら検証用プロセスを起動します。
.PARAMETER FilePath
起動するコマンドまたは実行ファイル。
.PARAMETER ArgumentList
起動コマンドに渡す引数列。必要な引用符を含めて指定します。
.PARAMETER WorkingDirectory
子プロセスの作業ディレクトリ。
.PARAMETER LogDirectory
標準出力と標準エラーのログを保存する既存のディレクトリ。
.PARAMETER Name
標準出力のName.outと標準エラーのName.errを区別するベースファイル名。
.OUTPUTS
System.Diagnostics.Process
起動したプロセス。呼び出し元は必要に応じて停止・終了待機し、プロセスのハンドルを解放します。
#>
function Start-LoggedCheckServer {
    param(
        [string]$FilePath,
        [string]$ArgumentList,
        [string]$WorkingDirectory,
        [string]$LogDirectory,
        [string]$Name
    )

    $startOptions = @{
        FilePath = $FilePath
        ArgumentList = $ArgumentList
        WorkingDirectory = $WorkingDirectory
        RedirectStandardOutput = Join-Path $LogDirectory "$Name.out"
        RedirectStandardError = Join-Path $LogDirectory "$Name.err"
        WindowStyle = 'Hidden'
        PassThru = $true
    }
    Start-Process @startOptions
}

<#
.SYNOPSIS
指定URLをブラウザーで開くよう要求し、Enterによる手動確認の完了入力を待ちます。
.PARAMETER Uri
ユーザーが確認するフロントエンドのURL。
.NOTES
確認中の記録はスクリプト終了時に失われることを案内します。
#>
function Show-FrontendForManualCheck {
    param([string]$Uri)

    Write-Host "ブラウザーが開かない場合は $Uri を開いてください。"
    Write-Host '記録はメモリ上に保存され、スクリプトの終了時に失われます。'
    Start-Process -FilePath 'explorer.exe' -ArgumentList $Uri -WindowStyle Hidden
    Read-Host '画面と記録操作の確認を終えたらEnterを押してください' | Out-Null
}

<#
.SYNOPSIS
動作中の検証用プロセスを停止して終了を待ち、プロセスハンドルを解放します。
.PARAMETER Process
Start-LoggedCheckServerが返した、この確認で起動したプロセス。
.PARAMETER StopProcessTree
指定時は対象とその子プロセスをまとめて停止します。
.NOTES
既に終了している場合は停止操作を行わずハンドルだけを解放します。
#>
function Stop-CheckServer {
    param([System.Diagnostics.Process]$Process, [switch]$StopProcessTree)

    if (-not $Process.HasExited) {
        if ($StopProcessTree) {
            & taskkill.exe /PID $Process.Id /T /F | Out-Null
        } else {
            $Process.Kill()
        }
        $Process.WaitForExit()
    }
    $Process.Dispose()
}

<#
.SYNOPSIS
APIから順にサーバーを起動して正常応答を待ち、手動確認を行います。
.PARAMETER Api
業務APIの起動設定。
.PARAMETER Frontend
フロントエンドの起動設定。
.PARAMETER LogPrefix
この確認専用の一時ログディレクトリ名に使用する接頭辞。
.PARAMETER StartupFailureMessage
起動したサーバーのヘルス確認が失敗した場合に、起動設定、プロセス、ログディレクトリを受け取り、例外の内容として通知する診断を返す処理。
.PARAMETER StopProcessTree
指定時は確認終了時に起動したプロセスツリーを停止します。
.NOTES
プロセス起動自体が例外になった場合は診断処理を呼ばず、その例外を伝えます。サーバーの起動・確認処理を抜ける際は、成否にかかわらず今回起動したプロセスの停止とログの削除を試みます。
#>
function Invoke-FrontendCheck {
    param(
        [hashtable]$Api,
        [hashtable]$Frontend,
        [string]$LogPrefix,
        [scriptblock]$StartupFailureMessage,
        [switch]$StopProcessTree
    )

    foreach ($item in @($Api, $Frontend)) {
        if ($item.File -eq 'dotnet') { Set-DotnetCheckServerArguments -Server $item }
    }

    $processes = [System.Collections.Generic.List[System.Diagnostics.Process]]::new()
    $logs = [IO.Directory]::CreateTempSubdirectory($LogPrefix)
    try {
        foreach ($item in @($Api, $Frontend)) {
            $process = Start-LoggedCheckServer -FilePath $item.File -ArgumentList $item.Args -WorkingDirectory $item.Dir `
                -LogDirectory $logs.FullName -Name $item.Name
            $processes.Add($process)

            $ready = Wait-HealthEndpoint -Process $process -Uri "$(Get-CheckServerUri $item.Port)/api/health"
            if (-not $ready) {
                throw (& $StartupFailureMessage $item $process $logs.FullName)
            }
        }

        Show-FrontendForManualCheck -Uri (Get-CheckServerUri $Frontend.Port)
    } finally {
        foreach ($process in $processes) {
            Stop-CheckServer -Process $process -StopProcessTree:$StopProcessTree
        }
        $logs.Delete($true)
    }
}
