@echo off
setlocal
pushd "%~dp0" || exit /b 1
call build.cmd
if errorlevel 1 goto failed
Visionright.exe --self-test
if errorlevel 1 goto failed
echo Built and checked Visionright.exe. Keep its runtime files beside it.
popd
exit /b 0

:failed
set "result=%errorlevel%"
echo Build or self-test failed. No verified release was produced.
popd
exit /b %result%
