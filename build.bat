@echo off
setlocal
pushd "%~dp0" || exit /b 1
call build.cmd
if errorlevel 1 goto failed
set "check=%TEMP%\Visionright-build-%RANDOM%-%RANDOM%"
mkdir "%check%" || goto failed
copy /b Visionright.exe "%check%\Visionright.exe" >nul
if errorlevel 1 goto failed
pushd "%check%" || goto failed
.\Visionright.exe --self-test
set "result=%errorlevel%"
popd
del "%check%\Visionright.exe"
rmdir "%check%"
if not "%result%"=="0" goto report
echo Built and checked standalone Visionright.exe.
popd
exit /b 0

:failed
set "result=%errorlevel%"
:report
echo Build or self-test failed. No verified release was produced.
popd
exit /b %result%
