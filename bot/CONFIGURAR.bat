@echo off
cd /d "%~dp0"
powershell -NoProfile -Command "$s=Read-Host 'Token do Tiger Stream' -AsSecureString; $t=[System.Net.NetworkCredential]::new('', $s).Password; $g=Read-Host 'ID do servidor Discord'; if($g -notmatch '^\d{17,20}$' -or $t -notmatch '^[A-Za-z0-9._-]+$'){throw 'Dados invalidos'}; [IO.File]::WriteAllText((Join-Path (Get-Location) '.env'),('DISCORD_TOKEN='+$t+[Environment]::NewLine+'DISCORD_GUILD_ID='+$g+[Environment]::NewLine))"
if errorlevel 1 (pause & exit /b 1)
call npm install --no-audit --no-fund
pause
