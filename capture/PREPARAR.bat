@echo off
cd /d "%~dp0"
powershell -NoProfile -File "%~dp0preparar.ps1"
pause
