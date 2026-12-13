@echo off
setlocal
cd /d "%~dp0"
title Pro Pixel Football - Game Day
set "editor=C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe"
set "game=%CD%\Builds\GameDay\Pro Pixel Football.exe"
if exist "%game%" if /I not "%~1"=="rebuild" goto play
if not exist "%editor%" (
  echo Unity 6000.6.12f1 was not found. Install it through Unity Hub.
  pause
  exit /b 1
)
if not exist Logs mkdir Logs
echo Building Pro Pixel Football. The first import may take several minutes.
echo Keep this window open. Build output: Logs\WindowsDev.log
start "" /wait "%editor%" -batchmode -quit -nographics -buildTarget Win64 -projectPath "%CD%" -executeMethod ProPixelFootball.EditorTools.MainMenuBuilder.WindowsDev -logFile "%CD%\Logs\WindowsDev.log"
if errorlevel 1 goto failed
if not exist "%game%" goto failed
:play
if exist "%CD%\InitialSaves\league.json" if not exist "%CD%\Builds\GameDay\Saves\league.json" (
  if not exist "%CD%\Builds\GameDay\Saves" mkdir "%CD%\Builds\GameDay\Saves"
  copy /-Y "%CD%\InitialSaves\league.json" "%CD%\Builds\GameDay\Saves\league.json" >nul
  if errorlevel 1 (
    echo Could not copy the initial league. Your original save is unchanged.
    pause
    exit /b 1
  )
)
start "" "%game%" -screen-fullscreen 0 -screen-width 1280 -screen-height 720
exit /b 0
:failed
echo Unity did not finish. Check that Unity Hub is signed in and this project is closed.
if exist Logs\WindowsDev.log start "" notepad.exe "%CD%\Logs\WindowsDev.log"
pause
exit /b 1
