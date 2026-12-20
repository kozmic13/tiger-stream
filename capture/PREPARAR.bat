@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0preparar.ps1"
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" echo Falha no preparador. Codigo: %RESULT%
pause
exit /b %RESULT%
