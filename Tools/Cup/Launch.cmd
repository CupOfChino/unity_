@echo off
setlocal
cd /d "%~dp0..\.."
set "DOTNET_CLI_TELEMETRY_OPTOUT=1"
set "DOTNET_NOLOGO=1"
where dotnet >nul 2>nul || (echo Install .NET SDK 6 or later. & pause & exit /b 1)
set "EXTRA=--draws 8"
set "CONFIG=Release"
set "OUT=%CD%\Octagon\Results"
if /i "%~1"=="quick" set "EXTRA=--quick"
if /i "%~1"=="sample" (
  set "CONFIG=Sample"
  set "EXTRA="
  set "OUT=%~f2\Results"
)
dotnet build Tools\Cup -c %CONFIG% --no-incremental --nologo -v:q
if errorlevel 1 (pause & exit /b 1)
dotnet run --project Tools\Cup -c %CONFIG% --no-build -- --blind %EXTRA%
if errorlevel 1 (pause & exit /b 1)
if defined PROJECTDUEL_NO_WATCH exit /b 0
if exist Builds\Windows\ProjectDuel.exe (
  call "Octagon\Watch.cmd" "%OUT%"
) else (
  start "" "%OUT%\index.html"
)
