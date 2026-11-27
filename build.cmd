@echo off
rem Offline x64 build with the Windows .NET Framework compiler and vendored WebView2 SDK files.
setlocal
pushd "%~dp0"
if not exist "runtimes\win-x64\native\WebView2Loader.dll" (echo Missing x64 WebView2 loader. Extract the entire distribution. & popd & exit /b 1)
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warnaserror+ /optimize+ /platform:x64 /target:exe /win32manifest:Visionright.manifest /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.Web.Extensions.dll /r:Microsoft.Web.WebView2.Core.dll /r:Microsoft.Web.WebView2.WinForms.dll /resource:PixelCartridges.png,Visionright.PixelCartridges.png /resource:VideoPlayer.html,Visionright.VideoPlayer.html /resource:VideoLocal.js,Visionright.VideoLocal.js /resource:VideoYouTube.js,Visionright.VideoYouTube.js /out:Visionright.exe *.cs
set "result=%errorlevel%"
popd
exit /b %result%