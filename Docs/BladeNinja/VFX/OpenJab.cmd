@echo off
setlocal
set "NODE_PATH=%NODE_PATH%;%USERPROFILE%\.cache\codex-runtimes\codex-primary-runtime\dependencies\node\node_modules"
call "%~dp0Open.cmd" --jab %*
