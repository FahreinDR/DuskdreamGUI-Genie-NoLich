@echo off
rem Builds DuskdreamGUI.dll with the C# compiler that comes with Windows (.NET Framework 4).
rem Put this folder inside "Genie Client 4" (next to Plugins), then double-click this file.
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
set "PLUGINS=%~dp0..\Plugins"
if not exist "%PLUGINS%\Interfaces.dll" (
  echo Can't find Plugins\Interfaces.dll. Put this folder inside "Genie Client 4".
  pause
  exit /b 1
)
"%CSC%" /nologo /target:library /optimize+ /warn:1 /out:DuskdreamGUI.dll /reference:"%PLUGINS%\Interfaces.dll" /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll src\*.cs > build-log.txt 2>&1
set ERR=%ERRORLEVEL%
type build-log.txt
if not "%ERR%"=="0" (
  echo.
  echo BUILD FAILED - the errors are in build-log.txt
  pause
  exit /b 1
)
echo Built DuskdreamGUI.dll
copy /y DuskdreamGUI.dll "%PLUGINS%\DuskdreamGUI.dll" >nul 2>&1
if errorlevel 1 (
  echo Couldn't copy it into Plugins - close Genie and run this again.
) else (
  echo Copied into Plugins. Start Genie.
)
echo BUILD OK>> build-log.txt
pause
