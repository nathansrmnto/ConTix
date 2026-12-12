@echo off
setlocal
set "SCRIPT=%~dp0scripts\windows\Install-ConTix.UI.ps1"
if not exist "%SCRIPT%" set "SCRIPT=%~dp0scripts\windows\Install-ConTix.ps1"
if not exist "%SCRIPT%" set "SCRIPT=%~dp0Install-ConTix.ps1"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%SCRIPT%" %*
if errorlevel 1 (
    echo.
    echo Installation failed. Review the log in %%LOCALAPPDATA%%\ConTix\logs.
    pause
    exit /b 1
)
exit /b 0
