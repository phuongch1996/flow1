@echo off
setlocal
set "SRC=%~dp0"
set "DST=E:\FLow"
for %%I in ("%SRC%.") do set "SRCABS=%%~fI"
if /I "%SRCABS%"=="%DST%" (
  echo Project is already in E:\FLow.
  goto DONE
)
if not exist "E:\" (
  echo Cannot find E: drive. Extract the project there manually or change DST in this file.
  pause
  exit /b 1
)
if not exist "%DST%" mkdir "%DST%"
robocopy "%SRCABS%" "%DST%" /E /XD Library Temp Obj Logs .git /XF INSTALL_TO_E_FLOW.bat
if errorlevel 8 (
  echo Copy failed. Check permissions and disk space.
  pause
  exit /b 1
)
echo Successfully copied project to %DST%
:DONE
echo Open Unity Hub and Add project from disk: %DST%
pause
endlocal
