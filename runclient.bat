@echo off
REM CMU14
call powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tools\build-content-local.ps1" -Configuration Tools -Target Client
if errorlevel 1 goto :failed

dotnet "%~dp0bin\Content.Client\Content.Client.dll"
goto :done

:failed
echo.
echo The shared client/server build failed. The client was not started.

:done
pause
