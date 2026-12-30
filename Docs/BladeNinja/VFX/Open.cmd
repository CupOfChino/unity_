@echo off
setlocal
chcp 65001 >nul
set "NODE_EXE=node.exe"
where node.exe >nul 2>nul
if errorlevel 1 set "NODE_EXE=%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\node\bin\node.exe"
"%NODE_EXE%" "%~dp0start.cjs" %*
if errorlevel 1 pause
