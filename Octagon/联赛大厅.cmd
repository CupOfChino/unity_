@echo off
setlocal
cd /d "%~dp0..\Tools\League"
set "DUEL_NODE=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\node\bin\node.exe"
if defined PROJECTDUEL_INK if exist "%PROJECTDUEL_INK%\runtime\node.exe" set "DUEL_NODE=%PROJECTDUEL_INK%\runtime\node.exe"
if not exist "%DUEL_NODE%" set "DUEL_NODE=node.exe"
if /i "%~1"=="--check" (
  "%DUEL_NODE%" server.cjs --check
  exit /b
)
powershell.exe -NoProfile -NonInteractive -Command "try { $node = (Get-Command $env:DUEL_NODE -ErrorAction Stop).Source; if ([int]((& $node -p process.versions.node).Split('.')[0]) -lt 20) {throw 'Node.js 20+ required'}; Start-Process -FilePath $node -ArgumentList 'server.cjs' -WorkingDirectory (Get-Location).Path -WindowStyle Hidden } catch {Write-Error $_; exit 1}"
if errorlevel 1 pause
