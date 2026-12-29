@echo off
setlocal
cd /d "%~dp0.."
set "OUT=%~dp0Results"
if not "%~1"=="" set "OUT=%~f1"
if not exist "%OUT%\inputs.bin" (echo Run the tournament first. & pause & exit /b 1)
if not exist Builds\Windows\ProjectDuel.exe (echo Build the Windows player in Unity first. & pause & exit /b 1)
start "" "Builds\Windows\ProjectDuel.exe" -duelWatch "%OUT%"
