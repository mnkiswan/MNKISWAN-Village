@echo off
setlocal
pushd "%~dp0"
if not exist "MNKISWAN.exe" (
  echo Extract the complete Windows ZIP first and run the launcher next to MNKISWAN.exe.
  pause
  exit /b 1
)
start "MNKI" "MNKISWAN.exe" -screen-fullscreen 0 -screen-width 960 -screen-height 540 -AuthProfile KingdomGround -kingHost -kingWatch -logFile "%TEMP%\MNKISWAN-Ground.log"
echo Launching the host. SWAN will join in ten seconds.
powershell.exe -NoProfile -NonInteractive -Command "Start-Sleep -Seconds 10"
start "SWAN" "MNKISWAN.exe" -screen-fullscreen 0 -screen-width 960 -screen-height 540 -AuthProfile KingdomAir -kingJoin -kingWatch -logFile "%TEMP%\MNKISWAN-Air.log"
popd
endlocal
