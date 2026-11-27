VISIONRIGHT | WINDOWS X64 USER GUIDE
====================================

Start here
----------
Download Visionright.exe for Windows x64 with .NET Framework 4.6.2 or
later. The EXE runs without adjacent DLLs or a runtimes folder. The
optional portable ZIP includes the same EXE and these instructions.
Close TRCC first: only one program should drive the panel.
Run as a standard user. The app starts in the taskbar notification area
without showing a window or starting a USB stream. Double-click its red
icon (check "Show hidden icons") to open the studio. Confirm the monitor
in Source, then select a mode and press Start streaming.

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

Link deck
---------
Choose Deck to see ten tiles. Click an empty tile or choose its number
under Tile to edit. Select Web link for a label and an http:// or https://
address, or Live stat for a local Windows counter. Live stat offers GPU
load, dedicated GPU memory, CPU load, RAM, disk and network throughput,
committed memory and process count. Leave a stat's label blank to use
its metric name, or give it your own label.
Choose a tile color or type a six-digit hex value (for example #2468AC),
then select Save tile. Text switches to black or white for contrast.
Press a saved link in the studio preview to open it in your default
browser. Pressing a stat selects it for editing, never opens a link.
Live readings update about once a second while the studio or deck
monitor is visible, or while streaming. An idle board with neither
window visible does not sample.
Warming up and Unavailable are not measured zeroes; some GPU counters
depend on the Windows graphics driver. Start streaming mirrors the
board (labels and live readings), not any linked web page.
The supported LCD output does not provide touch input to this feature.

Using the deck as a Windows monitor
-----------------------------------
With a signed MttVDD driver and a prepared 1280x480 output, choose Deck.
The studio automatically reuses the eligible extended output or attaches
a uniquely identified, prepared one. Opening a studio saved in Deck mode
or explicitly starting a saved Deck stream also requests the monitor.
It does not install a driver. Keep your physical monitor primary; use
Extend rather than Duplicate. Look under "Using the deck" for the monitor
name, edge and crossing point. These refer to the Windows display map,
not the physical position of the panel in your case.

Already extended? Visionright leaves the display where it is. On first
attachment it prefers the center below your main screen, or another
clear, reachable edge if that spot is occupied. To change it, arrange
the virtual screen in Windows Settings > System > Display while the
Deck is open. Make two edges touch; just touching corners is not enough.
Visionright remembers the edge and offset relative to an identifiable
neighbour, even if Windows renumbers that monitor. If it is unplugged
or the old spot no longer fits, Visionright uses the current layout.

Click Start streaming to see the virtual monitor and its pointer on
the USB panel. Move your mouse onto it and left-click a saved link to
open it in your default browser. Stat tiles and empty tiles do not
launch anything. Configure tiles in the studio. The monitor streams
what is visible there, including other windows if they cover the deck.

Hiding the studio leaves the deck monitor usable. Stop pauses USB only.
Close deck monitor, change modes, or exit Visionright to close the board.
A monitor that was already extended stays extended. Only an output this
process attached is eligible for detachment. Closing the monitor keeps
this Deck visit board-only until you explicitly reopen it or leave and
select Deck again. If setup fails, "Board only" means there is no screen
for the mouse to enter. Check the driver and Windows Display settings,
then click Retry deck monitor. To use the non-interactive USB grid
instead, explicitly choose Stream board only. Just launching the EXE
into the tray at sign-in still does not attach a monitor or start USB.

Privacy and support
-------------------
Selected desktop pixels are sent to the connected panel. The studio
does not upload screenshots, local video files or sensor readings.
Selecting YouTube connects the official embedded player to YouTube.
The app reads the local computer name for its default display title.
Set a custom title before publicly displaying the panel if preferred.

Local preferences and status live under %LOCALAPPDATA%\Visionright:
  settings.ini       Can contain display identities, the chosen title,
                     local video path or YouTube link, loop points, and
                     deck labels and URLs. Avoid saving secret links.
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

Only one copy runs at a time. X hides the studio without stopping a
stream. Double-click the tray icon to reopen it. To quit, right-click
the icon and choose Exit Visionright.

For automatic launch after you sign in, right-click the tray icon and
enable Start at Windows sign-in. Uncheck it to turn it off. This setting
is per Windows user, off by default, and starts the app in the background,
not before sign-in or as a service. If you move the portable EXE, enable
the option again from its new location. Windows Startup Apps policy may
prevent sign-in launch.
Windows lock pauses streaming; disconnect the panel if the last image
must no longer be visible. No fan, pump or firmware controls are used.

Useful commands (Command Prompt, from the folder containing the EXE):
  Visionright.exe --self-test       Offline software checks; no panel needed.
  Visionright.exe --licenses        Read all bundled licenses and notices.
  Visionright.exe --display-status  Read-only Windows display diagnostics.
  Visionright.exe --inspect         Read USB report sizes; send no images.
  Visionright.exe --probe           Query the panel identity; send no images.
  Visionright.exe --start           Start streaming using saved preferences.
For a diagnostic that must finish before the next Command Prompt command,
use start "" /wait Visionright.exe --self-test (or the desired switch).
Exit the studio before --inspect or --probe. For problems with an optional
driver, use its publisher's tools; do not disable Windows trust settings.

Video uses the installed Microsoft Edge WebView2 Runtime; Visionright
does not bundle or install that runtime or Windows/.NET components.
Independent, unofficial software. Not affiliated with or supported by
Thermalright. Provided AS IS; see LICENSE and THIRD-PARTY-NOTICES.md
or run Visionright.exe --licenses before use.
