@echo off
rem Offline x64 build with the Windows .NET Framework compiler and vendored WebView2 SDK files.
setlocal
pushd "%~dp0" || exit /b 1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /warnaserror+ /optimize+ /platform:x64 /target:winexe /win32manifest:src\Visionright.manifest ^
 /win32icon:docs\media\visionright.ico ^
 /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.IO.Compression.dll /r:System.Web.Extensions.dll /r:vendor\WebView2\Microsoft.Web.WebView2.Core.dll ^
 /resource:vendor\WebView2\Microsoft.Web.WebView2.Core.dll,Visionright.Microsoft.Web.WebView2.Core.dll ^
 /resource:vendor\WebView2\win-x64\WebView2Loader.dll,Visionright.WebView2Loader.dll ^
 /resource:LICENSE,Visionright.LICENSE /resource:DATA-SOURCES.txt,Visionright.DATA-SOURCES.txt /resource:THIRD-PARTY-NOTICES.md,Visionright.THIRD-PARTY-NOTICES.md ^
 /resource:licenses\Microsoft.Web.WebView2\LICENSE.txt,Visionright.licenses/Microsoft.Web.WebView2/LICENSE.txt ^
 /resource:licenses\Microsoft.Web.WebView2\NOTICE.txt,Visionright.licenses/Microsoft.Web.WebView2/NOTICE.txt ^
 /resource:src\Resources\PixelCartridges.png,Visionright.PixelCartridges.png /resource:src\Resources\VideoPlayer.html,Visionright.VideoPlayer.html ^
 /resource:src\Resources\VideoLocal.js,Visionright.VideoLocal.js /resource:src\Resources\VideoYouTube.js,Visionright.VideoYouTube.js ^
 /out:Visionright.exe src\*.cs src\Designs\*.cs tests\SelfTest.cs tests\TelemetryTests.cs tests\LiveFixtures.cs tests\LiveTests.cs
set "result=%errorlevel%"
popd
exit /b %result%