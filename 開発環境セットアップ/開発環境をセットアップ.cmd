@echo off
setlocal EnableExtensions DisableDelayedExpansion
chcp 65001 >nul

call :FindPowerShell
if defined PWSH_EXE goto :RunSetup
if /i "%~1"=="-Plan" goto :MissingPowerShell

for /f "delims=" %%I in ('where.exe $PATH:winget.exe 2^>nul') do if not defined WINGET_EXE set "WINGET_EXE=%%I"
if not defined WINGET_EXE goto :MissingWinGet

echo PowerShell 7 をインストールします。
"%WINGET_EXE%" install --id Microsoft.PowerShell --exact --source winget --accept-package-agreements --accept-source-agreements
set "INSTALL_RESULT=%ERRORLEVEL%"
call :FindPowerShell
if defined PWSH_EXE goto :RunSetup
if not "%INSTALL_RESULT%"=="0" goto :InstallFailed
goto :MissingPowerShell

:RunSetup
"%PWSH_EXE%" -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dpn0.ps1" %*
set "SETUP_RESULT=%ERRORLEVEL%"
if "%SETUP_RESULT%"=="0" exit /b 0
echo.
echo 開発環境セットアップは終了コード %SETUP_RESULT% で停止しました。上の案内を確認してください。
goto :Stop

:MissingWinGet
echo WinGet が見つかりません。Microsoft Store から App Installer を入れ、このファイルをもう一度開いてください。
set "SETUP_RESULT=1"
goto :Stop

:MissingPowerShell
echo PowerShell 7 を起動できません。インストールの完了を確認してから、このファイルをもう一度開いてください。
set "SETUP_RESULT=1"
goto :Stop

:InstallFailed
echo PowerShell 7 のインストールに失敗しました。終了コード %INSTALL_RESULT% です。
set "SETUP_RESULT=%INSTALL_RESULT%"
goto :Stop

:Stop
if "%~1"=="" pause
exit /b %SETUP_RESULT%

:FindPowerShell
set "PWSH_EXE="
if defined ProgramW6432 if exist "%ProgramW6432%\PowerShell\7\pwsh.exe" set "PWSH_EXE=%ProgramW6432%\PowerShell\7\pwsh.exe"
if not defined PWSH_EXE if exist "%ProgramFiles%\PowerShell\7\pwsh.exe" set "PWSH_EXE=%ProgramFiles%\PowerShell\7\pwsh.exe"
if defined PWSH_EXE exit /b 0
for /f "delims=" %%I in ('where.exe $PATH:pwsh.exe 2^>nul') do (
    if not defined PWSH_EXE (
        "%%I" -NoProfile -Command "if ($PSVersionTable.PSVersion.Major -lt 7) { exit 1 }" >nul 2>&1
        if not errorlevel 1 set "PWSH_EXE=%%I"
    )
)
exit /b 0
