@echo off
setlocal
cd /d "%~dp0..\.."
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_NOLOGO=1"
where dotnet >nul 2>nul || (echo Install .NET SDK 6 or later. & pause & exit /b 1)
set "EXTRA="
if /i "%~1"=="quick" set "EXTRA=--quick"
dotnet build Tools\Cup -c Release --no-incremental --nologo -v:q
if errorlevel 1 (pause & exit /b 1)
dotnet run --project Tools\Cup -c Release --no-build -- --blind %EXTRA%
if errorlevel 1 (pause & exit /b 1)
if defined PROJECTDUEL_NO_WATCH exit /b 0
if exist Builds\Windows\ProjectDuel.exe (
  call "Octagon\Watch.cmd"
) else (
  start "" "Octagon\Results\index.html"
)
