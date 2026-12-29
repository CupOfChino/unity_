@echo off
if not exist "%~dp0Results\index.html" (echo Run the tournament first. & pause & exit /b 1)
start "" "%~dp0Results\index.html"
