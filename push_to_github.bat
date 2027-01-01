@echo off
setlocal
cd /d "%~dp0"
for %%F in ("%~dp0*GitHub*.exe") do (
    "%%~fF" %*
    exit /b %errorlevel%
)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\sync_to_github.ps1" %*
echo.
pause
