@echo off
rem Remove Bambu Studio's cached copy of the Phrozen vendor profiles.
rem Use this when Bambu shows:
rem   Failed loading configuration file ...\system/Phrozen/process/...
rem No administrator rights needed. Close Bambu Studio first.
setlocal
set FOUND=0
for %%D in ("%APPDATA%\BambuStudio" "%APPDATA%\BambuStudioBeta") do (
    if exist "%%~D\system\Phrozen" (
        rmdir /s /q "%%~D\system\Phrozen"
        echo removed %%~D\system\Phrozen
        set FOUND=1
    )
    if exist "%%~D\system\Phrozen.json" (
        del /q "%%~D\system\Phrozen.json"
        echo removed %%~D\system\Phrozen.json
        set FOUND=1
    )
)
if "%FOUND%"=="0" echo Nothing to clean - no cached Phrozen vendor found.
echo.
echo Now start Bambu Studio again. It will re-read the installed profiles.
pause
