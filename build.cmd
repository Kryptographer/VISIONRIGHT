@echo off
rem Offline x64 build with the Windows .NET Framework compiler and vendored WebView2 SDK files.
setlocal
pushd "%~dp0" || exit /b 1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warnaserror+ /optimize+ /platform:x64 /target:winexe /win32manifest:Visionright.manifest ^
 /win32icon:docs\media\visionright.ico ^
 /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.Web.Extensions.dll /r:Microsoft.Web.WebView2.Core.dll ^
 /resource:Microsoft.Web.WebView2.Core.dll,Visionright.Microsoft.Web.WebView2.Core.dll ^
 /resource:runtimes\win-x64\native\WebView2Loader.dll,Visionright.WebView2Loader.dll ^
 /resource:LICENSE,Visionright.LICENSE /resource:DATA-SOURCES.txt,Visionright.DATA-SOURCES.txt /resource:THIRD-PARTY-NOTICES.md,Visionright.THIRD-PARTY-NOTICES.md ^
 /resource:licenses\Microsoft.Web.WebView2\LICENSE.txt,Visionright.licenses/Microsoft.Web.WebView2/LICENSE.txt ^
 /resource:licenses\Microsoft.Web.WebView2\NOTICE.txt,Visionright.licenses/Microsoft.Web.WebView2/NOTICE.txt ^
 /resource:PixelCartridges.png,Visionright.PixelCartridges.png /resource:VideoPlayer.html,Visionright.VideoPlayer.html ^
 /resource:VideoLocal.js,Visionright.VideoLocal.js /resource:VideoYouTube.js,Visionright.VideoYouTube.js /out:Visionright.exe *.cs
set "result=%errorlevel%"
popd
exit /b %result%