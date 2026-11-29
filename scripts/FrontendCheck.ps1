. (Join-Path $PSScriptRoot 'Wait-HealthEndpoint.ps1')

function Get-CheckServerUri {
    param([int]$Port)

    "http://localhost:$Port"
}

function New-DotnetCheckServer {
    param([string]$Directory, [int]$Port, [string]$Name)

    @{
        File = 'dotnet'
        Dir = $Directory
        Port = $Port
        Name = $Name
    }
}

function New-ApiCheckServer {
    param([string]$Root, [string]$Name)

    $directory = Join-Path $Root 'src/backends/aspnetcore/Kizamu.Backend.AspNetCore.Api'
    New-DotnetCheckServer -Directory $directory -Port 5213 -Name $Name
}

function Set-DotnetCheckServerArguments {
    param([hashtable]$Server)

    $dll = & dotnet msbuild $Server.Dir -nologo '-getProperty:TargetPath'
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($dll)) {
        throw "起動用DLLのパスを取得できませんでした。$($Server.Dir)"
    }

    $Server.Args = "`"$dll`" --urls $(Get-CheckServerUri $Server.Port) --environment Development"
}

function Assert-CheckPortsAvailable {
    param([int]$ApiPort, [int]$FrontendPort)

    $ports = [System.Net.NetworkInformation.IPGlobalProperties]::GetIPGlobalProperties().GetActiveTcpListeners().Port
    if ($ports -contains $ApiPort -or $ports -contains $FrontendPort) {
        throw "ポート${ApiPort}または${FrontendPort}が使用中です。既存のサーバーを停止してから実行してください。"
    }
}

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

function Show-FrontendForManualCheck {
    param([string]$Uri)

    Write-Host "ブラウザーが開かない場合は $Uri を開いてください。"
    Write-Host '記録はメモリ上に保存され、スクリプトの終了時に失われます。'
    Start-Process -FilePath 'explorer.exe' -ArgumentList $Uri -WindowStyle Hidden
    Read-Host '画面と記録操作の確認を終えたらEnterを押してください' | Out-Null
}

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
