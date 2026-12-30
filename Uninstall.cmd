@echo off
setlocal
echo First remove Direct Tab from chrome://extensions/ and close any direct windows.
echo This will remove the native helper registration, but preserve your isolated browser data.
pause
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Uninstall.ps1"
set "result=%ERRORLEVEL%"
pause
exit /b %result%
