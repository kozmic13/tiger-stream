@echo off
cd /d "%~dp0"
if not exist .env (echo Execute CONFIGURAR.bat primeiro. & pause & exit /b 1)
call npm start
pause
