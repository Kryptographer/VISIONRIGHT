VISIONRIGHT | WINDOWS X64 USER GUIDE
====================================

Start here
----------
Download Visionright.exe for Windows x64 with .NET Framework 4.6.2 or
later. The EXE runs without adjacent DLLs or a runtimes folder. The
optional portable ZIP includes the same EXE and these instructions.
Close TRCC first: only one program should drive the panel.
Run as a standard user, confirm the monitor in Source,
then select a mode and press Start streaming.

Supported: Thermalright Trofeo Vision 6.86-inch USB LCD, 1280x480,
USB 0416:5302, MI_00, PM=128 SUB=1. A matching USB ID alone does not
identify this screen. This is not a Thermaltake display utility.

Desktop controls
----------------
Panel area sends a movable region of the chosen monitor. Drag inside
the rectangle to move it, or drag an edge or corner to resize it.
Use 1:1 for pixel-for-pixel capture. Hide red outline hides the desktop
guide without stopping capture. "Move a window here" or Ctrl+Alt+P
fits a chosen window into the region.

Follow moves the region with the pointer. Fit shows the whole monitor,
adding bars if necessary. Fill crops the edges to fill the panel.
Signal controls frame rate (1-30 FPS), JPEG quality and rotation where
available. Actual throughput depends on content, hardware and USB.
Telemetry uses local Windows counters. A missing reading is not zero.

For an independent desktop
--------------------------
Standalone requires a signed, separately provisioned MttVDD virtual
display that offers 1280x480. Keep a physical monitor primary. Visionright
can reuse an eligible extended screen or attach a uniquely identified,
prepared output. It does not install, elevate, update or remove drivers.
Stop pauses streaming. On a normal mode switch or exit, only a screen
attached by this process is eligible for detachment. After an unexpected
exit, check Windows Display settings; an extended screen may still exist.

Video
-----
Choose a local file or paste one embeddable YouTube link. Choose Whole
video or Section; for example, From 0:12.5 Until 0:25 loops that interval.
Preview / apply plays it muted in the studio, not in a separate window.
Start streaming sends the picture to the panel. Local playback does not
upload the file. Video requires an up-to-date Microsoft Edge WebView2
Runtime; YouTube also requires internet access and permission to embed.
Click Play in the inline preview if YouTube asks for a user gesture.

Local video: Fit preserves the entire image, Fill crops without changing
proportions, and Stretch fills the panel even if the aspect ratio changes.
Use the 50-250% zoom control and drag the preview to reposition. Reset
framing restores centered Fit. YouTube lets you resize the complete
player (50-100%); its controls and built-in bars remain visible. Editing
picture framing does not restart the loop. Stop or leave Video to end it.

Privacy and support
-------------------
Selected desktop pixels are sent to the connected panel. The studio
does not upload screenshots, local video files or sensor readings.
Selecting YouTube connects the official embedded player to YouTube.
The app reads the local computer name for its default display title.
Set a custom title before publicly displaying the panel if preferred.

Local preferences and status live under %LOCALAPPDATA%\Visionright:
  settings.ini       Can contain display identities, the chosen title,
                     local video path or YouTube link, and loop points.
  status.txt         Mode, state, build ID, counters and timestamp.
  VideoWebView2\     WebView2's local application data.
  SdkCache\          On first Video use, the app extracts its embedded
                     x64 loader here and verifies its SHA-256 before use.
Legacy settings may be read from %LOCALAPPDATA%\ThermalrightDesktop.
Release archives contain none of this user data. Do not post settings,
screen captures, video links, serial numbers or local paths in support
requests. Share only the model, sanitized error, and expected behavior.

Troubleshooting
---------------
No image: close other panel software, check the USB connection, confirm
the physical model and source, then press Start streaming. The firmware
can revert to its built-in image when no frames arrive. The software
does not silently reset hardware or substitute a disconnected monitor.

Only one copy runs at a time. Double-click the tray icon to reopen it.
Windows lock pauses streaming; disconnect the panel if the last image
must no longer be visible. No fan, pump or firmware controls are used.

Useful commands (Command Prompt, from the folder containing the EXE):
  Visionright.exe --self-test       Offline software checks; no panel needed.
  Visionright.exe --licenses        Read all bundled licenses and notices.
  Visionright.exe --display-status  Read-only Windows display diagnostics.
  Visionright.exe --inspect         Read USB report sizes; send no images.
  Visionright.exe --probe           Query the panel identity; send no images.
  Visionright.exe --start           Start streaming using saved preferences.
Exit the studio before --inspect or --probe. For problems with an optional
driver, use its publisher's tools; do not disable Windows trust settings.

Video uses the installed Microsoft Edge WebView2 Runtime; Visionright
does not bundle or install that runtime or Windows/.NET components.
Independent, unofficial software. Not affiliated with or supported by
Thermalright. Provided AS IS; see LICENSE and THIRD-PARTY-NOTICES.md
or run Visionright.exe --licenses before use.
