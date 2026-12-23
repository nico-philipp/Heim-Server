@echo off
setlocal

:: Selbst-Elevation auf Admin-Rechte (UAC) bei Doppelklick
>nul 2>&1 net session
if %errorlevel% neq 0 (
    powershell -NoProfile -ExecutionPolicy Bypass -Command "Start-Process -FilePath '%~f0' -Verb RunAs"
    exit /b
)

:: Ins Verzeichnis der BAT wechseln (wichtig fuer relativen Pfad Server\Server\Server.csproj)
cd /d "%~dp0"

net stop homeserver || goto :fail
dotnet publish Server\Server\Server.csproj -c Release -o "D:\ProgramData\Csharp\Apps\Server" || goto :start_only
net start homeserver || goto :fail

echo Fertig.
pause
exit /b 0

:start_only
echo Publish fehlgeschlagen. Starte homeserver wieder...
net start homeserver
pause
exit /b 1

:fail
echo Fehler aufgetreten.
pause
exit /b 1