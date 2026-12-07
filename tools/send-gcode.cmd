@echo off
setlocal enabledelayedexpansion
rem Upload a sliced G-code to the Phrozen Arco and optionally start it.
rem
rem   send-gcode.cmd octo <ip> <apikey> <file.gcode> [start]
rem   send-gcode.cmd moon <ip> <apikey> <file.gcode> [start]
rem
rem   octo = OctoPrint-compatible API  (POST /api/files/local)
rem   moon = Moonraker                 (POST /server/files/upload)
rem Run probe-printer.cmd first to see which one the printer answers.
if "%~4"=="" (
    echo Usage: send-gcode.cmd octo^|moon ^<ip^> ^<apikey^> ^<file.gcode^> [start]
    exit /b 1
)
set MODE=%~1
set IP=%~2
set KEY=%~3
set FILE=%~4
set START=%~5
for %%F in ("%FILE%") do set NAME=%%~nxF

if /i "%MODE%"=="octo" goto octo
if /i "%MODE%"=="moon" goto moon
echo Unknown mode "%MODE%", use octo or moon.
exit /b 1

:octo
echo Uploading %NAME% to http://%IP%/api/files/local ...
if /i "%START%"=="start" (
    curl.exe -k -H "X-Api-Key: %KEY%" -F "file=@%FILE%" -F "print=true" "http://%IP%/api/files/local"
) else (
    curl.exe -k -H "X-Api-Key: %KEY%" -F "file=@%FILE%" -F "print=false" "http://%IP%/api/files/local"
)
goto done

:moon
echo Uploading %NAME% to http://%IP%/server/files/upload ...
curl.exe -k -H "X-Api-Key: %KEY%" -F "root=gcodes" -F "file=@%FILE%" "http://%IP%/server/files/upload"
if /i "%START%"=="start" (
    echo Starting print...
    curl.exe -k -H "X-Api-Key: %KEY%" -X POST "http://%IP%/printer/print/start?filename=%NAME%"
)
goto done

:done
echo.
echo Curl exit code: %ERRORLEVEL%
