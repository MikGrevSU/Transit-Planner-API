@echo off
setlocal
cd /d "%~dp0"
if exist ".local\sdk\dotnet.exe" (
    set "DOTNET_ROOT=%CD%\.local\sdk"
    set "PATH=%CD%\.local\sdk;%PATH%"
)
dotnet test TransitPlanner.sln
set "result=%errorlevel%"
if not "%1"=="--no-pause" pause
exit /b %result%
