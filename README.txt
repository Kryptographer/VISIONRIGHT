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

Two USB panels
--------------
Click Choose USB screen at the top right of Display Studio. If needed,
select Use as Panel 1, then choose Open as Panel 2 for the other device.
Use the USB screen picker to switch which panel you're editing; this
doesn't interrupt either stream. Each studio and tray icon shows a
panel number and short ID. Start one stream first to see which physical
unit it drives. Each panel has its own content, rotation, quality and
frame rate. Panel 1 keeps your existing settings. A new Panel 2 starts
in Telemetry, but does not stream until you press Start. The primary
tray icon's USB panels menu also lets you select a panel.

Use the same USB ports for panels without USB serial numbers. If a
panel is unplugged, its stream never switches to another device. If
Windows changes the ID after a port move, use Reassign Panel 1 or
open the new ID as Panel 2. Close second panel in its tray menu leaves
Panel 1 alone. Exit Visionright closes both. Sign-in startup only opens
the primary tray icon; it does not stream. The Ctrl+Alt+P shortcut,
Standalone and the interactive Windows Deck monitor are for Panel 1;
Panel 2 supports Deck in board-only mode.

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
Live weather, radar and market blocks and designs are described below.

Choosing a Telemetry design
---------------------------
In Telemetry, use the section picker under "Dashboard design", then
choose a design. The arrows step through all 80 designs. Existing saved
selections keep their names and block order. For large type, choose
"Bold and clear":

  Color Press  One color panel per reading, with a current-level bar.
  Front Row    One large reading and trace, plus a list of the rest.
  Beacon       Bright dials with bold figures and a peak marker for
               PC readings. Portrait also shows status and traces.

Under "Editorial instruments", Lime Sector has a lime and olive pit
board; Cut Slate frames the trace in espresso and orange; Night Etching
uses paper, serif numerals and engraved lines; Signal Register shows a
large orange reading above a segmented scale. Each features the first
block in the order and works in landscape or portrait on either panel.

Under "Paper and ink", Current bends a tessellated field and Stairloop
moves a bead around impossible stairs. "Paper" uses black on white and
"Ink" reverses it. Turn off Animate dashboard for still artwork and
live readings. Both orientations and both USB panels are supported.

Under "Mission intelligence", Orbital Relay gives each reading a ring,
Black Archive renders a debrief sheet of readings and history, and
Deep Signal sends readings down a perspective signal array. All work
in landscape or portrait, with or without decorative animation.

Use "Panel blocks" to choose one to six readings. Select a block and
press Earlier or Later to reorder it. The first is the large reading
in Front Row. Use fewer blocks if you want bigger figures.

PC traces and peak marks cover up to the past minute. Percentages use
a fixed 0-100 scale. The scale for rates, sizes and counts adjusts to
recent readings, so a full bar does not mean the device is at capacity.
WARMING means the counter is starting; OFFLINE means no current reading.
A gap in a trace is not a drop to zero. Turn off "Animate dashboard"
to stop decorative motion. Clocks still keep local time.

Live weather, radar and markets
-------------------------------
Telemetry can also show weather, a looping radar and market prices.
Open Telemetry and pick a design from "Weather and radar (NWS)",
"Markets (Yahoo)" or "Mix and match (live)", or add live blocks to the
panel: Weather now, Hourly outlook, 7-day forecast, Live radar, Weather
alerts, Wind and air, Quote 1 to 6 and Watchlist board. Up to six blocks
of any kind (PC and live) can share one layout. Locomotive Index shows
the whole mix, Noir gives the first block the most room and Scroll
cycles through the blocks. Scroll shows a grid with animation off.
The dedicated weather and market designs lay out their own panels;
the blocks you add scroll along their tape. Sensor designs show live
blocks as readings. For example, a radar block shows echo coverage,
not the map. A watchlist reading counts rising symbols out of those
with a known change. Missing rain chances show "--" rather than 0%.

Under "Live data" set:
  Weather place   A ZIP code, "City, ST", or latitude,longitude such as
                  40.71,-74.01. US places only. Nothing is looked up
                  until you enter one.
  Radar site      Optional. A NOAA radar site such as KOKX, or a region
                  such as CONUS or NORTHEAST. Blank uses the site the
                  National Weather Service assigns to your place, which
                  is not always the closest (New York City is assigned
                  KDIX in New Jersey; KOKX is centered on Long Island).
  Market watchlist  Up to six Yahoo Finance symbols separated by commas,
                  for example ^GSPC, AAPL, BTC-USD, EURUSD=X. Quote 1 to
                  6 follow this order.
  Units           US (F, mph) or metric (C, km/h).
The note under the fields says what is loading, live, stale or offline.
OFFLINE means the source has not answered yet; STALE means the last good
data is more than three refreshes old. A failing source never blanks the
rest of the dashboard.

Weather data come from the US National Weather Service (api.weather.gov)
and radar images from NOAA's RIDGE service (radar.weather.gov). Market
data come from Yahoo Finance's public chart endpoint, which is unofficial
and may change, be delayed or limit requests. Markets are not financial
advice. Refresh times: observations and radar every 5 minutes, forecasts
every 30, alerts every 2, quotes every 30 seconds while a market is open
(3 minutes when closed). A source that errors is retried with longer
and longer pauses. Deck tiles can show a live temperature, conditions,
wind, high and low, rain chance, alert, quote or a looping radar picture
the same way.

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
committed memory and process count. It also offers weather (temperature,
conditions, wind, high and low, rain chance, alert, and a looping live radar
picture) and Yahoo quotes 1 to
6 from the place and watchlist set under Telemetry > Live data; those
reach the internet as described under Privacy. Leave a stat's label blank
to use its metric name (a quote shows its symbol), or give it your own label.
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
Weather, radar and market blocks and designs connect to public services
over HTTPS, and only while one is on the panel (in the studio preview,
on a stream or on the Deck monitor). Nothing is sent when none is shown;
the default design makes no network request. The services see your IP
address and a Visionright user agent, and are sent only what they need:
  api.weather.gov and forecast.weather.gov (US National Weather Service)
    your place as typed (a ZIP code or city for forecast.weather.gov)
    and its latitude and longitude;
  radar.weather.gov (NOAA) the radar site name;
  query1.finance.yahoo.com (Yahoo Finance) your watchlist symbols.
No account, key or cookie is used or stored. The place, radar site,
units and watchlist are saved in settings.ini. Weather and market
designs may show that location and those symbols on the panel, so set
them with care before publicly displaying it.
The app reads the local computer name for its default display title.
Set a custom title before publicly displaying the panel if preferred.

Local preferences and status live under %LOCALAPPDATA%\Visionright:
  settings.ini       Can contain display identities, the chosen title,
                     local video path or YouTube link, loop points,
                     deck labels and URLs, and your weather place,
                     radar site and market watchlist. Avoid saving
                     secret links.
  status.txt         Mode, state, build ID, counters and timestamp.
  primary-panel.txt  The saved Panel 1 identity (a hash of its Windows HID path).
  Panels\            Separate second-panel settings, status and video data, keyed by ID.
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
  Visionright.exe --panels          List matching USB IDs; send no commands.
  Visionright.exe --inspect         Read USB report sizes; send no images.
  Visionright.exe --probe           Query the panel identity; send no images.
  Visionright.exe --start           Start streaming using saved preferences.
For a diagnostic that must finish before the next Command Prompt command,
use start "" /wait Visionright.exe --self-test (or the desired switch).
Exit the studio before --inspect or --probe. With two panels, append the
ID shown by --panels (for example, Visionright.exe --probe 0123456789ab).
For problems with an optional
driver, use its publisher's tools; do not disable Windows trust settings.

Video uses the installed Microsoft Edge WebView2 Runtime; Visionright
does not bundle or install that runtime or Windows/.NET components.
Independent, unofficial software. Not affiliated with or supported by
Thermalright. Provided AS IS; see LICENSE and THIRD-PARTY-NOTICES.md
or run Visionright.exe --licenses before use.
