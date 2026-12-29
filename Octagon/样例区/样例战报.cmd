@echo off
if not exist "%~dp0Results\index.html" (echo Run the sample first. & pause & exit /b 1)
start "" "%~dp0Results\index.html"
