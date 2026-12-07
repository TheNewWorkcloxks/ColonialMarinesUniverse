@echo off
REM CMU14
call powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tools\build-content-local.ps1" -Configuration Tools -Target Server
if errorlevel 1 goto :failed

dotnet "%~dp0bin\Content.Server\Content.Server.dll"
goto :done

:failed
echo.
echo The shared client/server build failed. The server was not started.

:done
pause
