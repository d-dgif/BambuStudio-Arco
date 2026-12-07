@echo off
setlocal
rem Probe which HTTP API the Phrozen Arco exposes on the LAN.
rem Usage: probe-printer.cmd 192.168.1.50
if "%~1"=="" (
    echo Usage: probe-printer.cmd ^<printer-ip^>
    exit /b 1
)
set IP=%~1
echo Probing %IP% (4s timeout per endpoint)...
echo.
echo --- OctoPrint-compatible API (Bambu Studio / Phrozen Orca use this one)
curl.exe -s -m 4 -k -i "http://%IP%/api/version"
echo.
echo --- Moonraker on port 7125
curl.exe -s -m 4 -k -i "http://%IP%:7125/server/info"
echo.
echo --- Moonraker on port 80
curl.exe -s -m 4 -k -i "http://%IP%/server/info"
echo.
echo --- OctoPrint printer state
curl.exe -s -m 4 -k -i "http://%IP%/api/printer"
echo.
echo If /api/version answered with "api": "1.0" or a Moonraker JSON, LAN printing works.
