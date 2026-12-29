# <img src="docs/media/visionright-mark.svg" width="46" height="46" alt=""> Visionright

Put a music player, a clock, live weather and radar, market quotes, or a muted video on the little screen in your PC. Visionright works with the **Thermalright Trofeo Vision 6.86-inch USB LCD (1280 × 480)**. You don't need to change the screen's built-in software.

[![Download standalone Visionright.exe for Windows x64](docs/media/download-windows.svg)](https://github.com/Kryptographer/VISIONRIGHT/releases/download/v1.0.0-rc.15/Visionright.exe)

**The EXE runs on its own.** No ZIP or adjacent DLLs are needed. If an older copy is running, right-click its tray icon and choose **Exit Visionright** first. After launching the new EXE, double-click the red tray icon to open the studio. The [portable Windows ZIP](https://github.com/Kryptographer/VISIONRIGHT/releases/download/v1.0.0-rc.15/Visionright-1.0.0-rc.15-win-x64.zip) contains the same EXE plus the guide and notices.

[Release notes](https://github.com/Kryptographer/VISIONRIGHT/releases/tag/v1.0.0-rc.15) · [SHA-256 checksums](https://github.com/Kryptographer/VISIONRIGHT/releases/download/v1.0.0-rc.15/SHA256SUMS.txt) · [Use two USB panels](#use-two-usb-panels) · [See the app](#inside-the-windows-app) · [Live weather and markets](#live-weather-radar-and-markets) · [Check your screen](#is-this-my-screen)

## Mission intelligence

Under **Telemetry → Dashboard design → Mission intelligence**, **Orbital Relay** maps each configured block to a cyan orbital ring. **Black Archive** prints time traces on a debrief sheet. **Deep Signal** sends live levels down a green perspective array. The boards use local readings and optional live blocks, not actual spacecraft data. Turn off **Animate dashboard** for still instruments with live readings.

[![Orbital Relay, Black Archive and Deep Signal showing sample readings.](docs/media/mission-intelligence.png)](docs/media/mission-intelligence.png)

## Paper and ink

Under **Telemetry → Dashboard design → Paper and ink**, **Paper Current** and **Ink Current** animate an interlocking tessellation. **Paper Stairloop** and **Ink Stairloop** follow a bead around four impossible flights of stairs. Paper designs use black ink on white; Ink designs reverse the contrast. Turn off **Animate dashboard** to freeze the artwork without stopping live readings.

[![The flowing tessellation and looping stairs, each in black on white and white on black.](docs/media/paper-and-ink.png)](docs/media/paper-and-ink.png)

## Editorial instruments

In **Telemetry → Dashboard design**, open **Editorial instruments**. **Lime Sector** pairs a chamfered olive pit board with electric lime; **Cut Slate** gives the featured trace a cinematic frame in espresso, cream and orange; **Night Etching** prints it on a warm paper plate with serif numerals and red ink; **Signal Register** uses orange numerals, corner brackets and a segmented scale.

[![Lime Sector, Cut Slate, Night Etching and Signal Register render the same six sample readings in four distinct layouts.](docs/media/editorial-instruments.png)](docs/media/editorial-instruments.png)

All four support [portrait orientation](docs/media/editorial-instruments-portrait.png). The first block is featured, the other blocks stay visible, and each USB panel can use a different design.

## Bold and clear

In **Telemetry → Dashboard design**, choose **Bold and clear** in the section picker. The three new designs in rc.11 use the same blocks as your existing dashboard. Your saved design and block order stay in place until you change them.

[![Color Press with six oversized readings, contrasting units and a HIGH label on GPU load.](docs/media/color-press.png)](docs/media/color-press.png)

**Color Press** gives each reading its own solid color and large type. The thin mark on a PC sensor's bar shows its peak over the last minute.

| [![Front Row prioritizes CPU load and its history next to five other readings.](docs/media/front-row.png)](docs/media/front-row.png) | [![Beacon uses blue and orange arcs on white with the current values centered inside.](docs/media/beacon.png)](docs/media/beacon.png) |
|---|---|
| **Front Row** puts the first block and its trace in the spotlight. Select a block under **Panel blocks** and use **Earlier** to move it to the front. | **Beacon** puts the number inside a daylight dial. In portrait, the extra room below the dials shows status and history. |

[See the three portrait layouts](docs/media/bold-portrait.png) · [How to choose blocks and read the meters](README.txt)

All **66 existing designs** have also been reworked for the 1280 × 480 and 480 × 1280 views. The examples below show Neon drift, Equalizer, Flip clock, Frogwater Farm, Island Relay and Forecast Ledger. These previews use fixed sample data, not current readings or alerts.

[![A large lead reading with neon traces, six LED meters, a split-flap clock and calendar, a pixel farm, an island with signal buoys and a seven-day forecast.](docs/media/telemetry-gallery.png)](docs/media/telemetry-gallery.png)

## Why I built it

When I bought my PC's Thermalright screen on Amazon, I assumed I could use it as a regular secondary display. Instead, I discovered it was locked to Thermalright's software, which only allowed me to display system information like CPU and GPU temperatures, usage, and other hardware stats. I couldn't use it to display my own windows, videos, or anything else.

I wasn't happy with that limitation, so I built **Visionright**.

Visionright unlocks the screen's potential, letting me use it as an actual display rather than just a hardware monitor. I can show any window from my desktop, play videos on a loop, and customize what appears on the screen, all without needing Thermalright's software running. It also has a [live side](#live-weather-radar-and-markets): real National Weather Service conditions, looping NOAA radar and Yahoo market quotes, mixed with your PC's sensors on the same board.

## What shows up on the panel?

![A looping tour of a sample music player followed by the pointer, a cropped view, the whole desktop, a separate workspace, computer readings, a clock and a muted video.](docs/media/panel-tour.gif)

[Silent 24-second video (MP4)](docs/media/panel-tour.mp4?raw=true) · [View all eight examples without animation](docs/media/panel-stills.jpg)

This is a generated preview, not a recording of someone's desktop or a camera pointed at the hardware. **Fill** cuts off the edges to use the whole screen; **Fit** keeps every edge and adds black bars. The computer readings and clock are drawn by Visionright itself using sample data.

## Live weather, radar and markets

The *Weather and radar (NWS)*, *Markets (Yahoo)* and *Mix and match (live)* designs use large type, ruled grids and indexed labels inspired by [Locomotive](https://www.awwwards.com/locomotive/). In rc.11 the forecast shows larger lows and rain chances, the watchlist has bolder signed changes, and the Noir and Scroll lists show readings alongside their labels.

The live captures in this section show the earlier **rc.10** layout on **28 November 2026 at about 10:45 a.m. Eastern** for **New York, NY**: current conditions from the National Weather Service's Central Park station (KNYC), its forecasts, the NOAA radar at Upton, NY (KOKX) and Yahoo Finance quotes. The CPU, memory, disk and network readings in the scrolling tapes are sample numbers.

[![Locomotive Sky for New York: 47 °F and cloudy at Central Park, feels like 46°, wind 3 mph, humidity 63%, high 52° and low 42°, a six-day outlook, a NOAA radar window for KOKX and the next 24 hours.](docs/media/live-sky.png)](docs/media/live-sky.png)

**Weather.** *Locomotive Sky* fills the panel with the current temperature, the outlook, a radar window and the next 24 hours, with a tape along the bottom for anything else you add.

[![The Radar Room design looping ten NOAA radar frames from KOKX over Long Island and the New York area, beside current conditions and the next 24 hours.](docs/media/live-radar-loop.gif)](docs/media/live-radar-loop.gif)

**Live radar.** *Radar Room* loops NOAA's RIDGE images for the KOKX radar (ten frames, the newest from 10:45 a.m.) beside the current conditions. The skies were quiet when this was captured, so the loop is mostly map with a few faint echoes; rain and storms keep NOAA's reflectivity colors.

[![Locomotive Tape showing the S&P 500 at 7,297.49 with its day chart, followed by the Nasdaq, the Dow, Bitcoin, Apple and Nvidia with sparklines and a scrolling ticker.](docs/media/live-tape.png)](docs/media/live-tape.png)

**Markets.** *Locomotive Tape* puts the first watchlist symbol (here the S&P 500, `^GSPC`) front and center with its day chart, then five more quotes beneath. It was a Saturday, so the S&P 500 shows **CLOSED** and holds Friday's session, while Bitcoin (`BTC-USD`) trades around the clock.

[![The Telemetry screen in the Visionright studio with New York, NY as the weather place, KOKX as the radar site, a six-symbol watchlist and a live preview of the Locomotive Index design mixing weather, radar, quotes and the PC's CPU load.](docs/media/studio-live.png)](docs/media/studio-live.png)

**Mix and match.** In the studio's **Telemetry** screen, **Live data** takes a weather place, a radar site and a watchlist, and **Panel blocks** lets any six blocks share one layout. Here *Locomotive Index* shows Weather now, Live radar, Quote 1, CPU load (a PC sensor), 7-day forecast and Watchlist board together. The preview is the actual output, including this PC's real CPU load.

[![A ten-tile Deck with live temperature, conditions, wind, today's high and low, a radar picture for KOKX, three quotes, and two ordinary web links.](docs/media/live-deck.png)](docs/media/live-deck.png)

**Deck tiles.** A Deck can mix live tiles with ordinary web links: temperature, conditions, wind, today's high and low, a looping radar picture, three quotes and two links to open in your browser.

<details>
<summary>More live designs, all with the same New York data</summary>

[![Forecast Ledger: a seven-day outlook with high and low bars, the next 24 hours, current conditions and alerts.](docs/media/live-forecast.png)](docs/media/live-forecast.png)

*Forecast Ledger* sets out the seven-day outlook with high and low bars and the chance of rain.

[![Ledger Board: a six-symbol watchlist with sparklines, prices and colored change chips beside a large S&P 500 quote.](docs/media/live-board.png)](docs/media/live-board.png)

*Ledger Board* is a watchlist with sparklines and green or red change chips beside one large quote.

[![Locomotive Index: a radar map, current conditions, a three-day outlook, an S&P 500 quote, an all-clear alerts tile and a watchlist.](docs/media/live-index.png)](docs/media/live-index.png)

*Locomotive Index* draws whichever blocks you pick on a light paper background.

[![Locomotive Noir: oversized current conditions on black beside five compact block rows.](docs/media/live-noir.png)](docs/media/live-noir.png)

*Locomotive Noir* is the high-contrast version: one hero block and compact rows for the rest.

[![Locomotive Scroll: a numbered list of blocks on the left with the Live radar block full size.](docs/media/live-scroll.png)](docs/media/live-scroll.png)

*Locomotive Scroll* slides through your blocks one at a time with an eased carousel, and a numbered index along the left.

</details>

- **Weather and radar** use the free [National Weather Service API](https://www.weather.gov/documentation/services-web-api) (no key): current conditions from the nearest observation station, the 7-day outlook, the next 24 hours, active warnings and watches, and wind and air. **Live radar** loops NOAA's [RIDGE](https://radar.weather.gov/) image for the radar site the Weather Service assigns to your place, or the one you choose.
- **Markets** use Yahoo Finance's public chart data (no key): price, change, session state and today's trace for up to six symbols such as `^GSPC`, `AAPL` or `BTC-USD`.
- **Mix and match.** In **Telemetry → Panel blocks**, *Block library* offers *Weather now*, *Hourly outlook*, *7-day forecast*, *Live radar*, *Weather alerts*, *Wind and air*, *Quote 1–6* and a *Watchlist board* beside the PC sensors. Any six can share a layout. Use *Locomotive Index*, *Noir* or *Scroll* for native widgets. Sensor layouts, including *Bold and clear*, show live blocks as readings rather than maps or full forecasts. Deck tiles can also show a live temperature, conditions, wind, alert, quote or a looping radar picture.
- **Set it up.** Under **Live data**, enter a **Weather place** (ZIP code, `City, ST`, or `latitude,longitude`), an optional **Radar site** (`KOKX`, or a region such as `CONUS`) and your **Market watchlist**, and choose US or metric units. Blank radar uses the site the Weather Service assigns, which for New York City is KDIX in New Jersey; the pictures above choose KOKX, which is centered on Long Island. The note beneath shows what is loading, live, stale or offline. Nothing is looked up until a live design or block is on the panel.

The weather service covers US places only. Yahoo's endpoint is unofficial and can change or limit requests; a source that fails shows **OFFLINE** or **STALE** instead of blanking the dashboard. Market data may be delayed and is not financial advice. Data come from public services over HTTPS; see [privacy](README.txt) and [credits](THIRD-PARTY-NOTICES.md).

## Inside the Windows app

**Live stats and shortcuts on one board.** This is the running studio in Windows Sandbox. The labels and links are examples; the readings come from the guest's Windows counters. The USB panel displays the grid, but does not send touch events.

[![Deck with GPU load, CPU load, GPU memory, RAM and other live stats alongside Project board and Notes links.](docs/media/sandbox-board-stats.png)](docs/media/sandbox-board-stats.png)

[Links-only deck](docs/media/sandbox-deck.png) · [Full Sandbox desktop](docs/media/sandbox-desktop.png) · [Custom color picker](docs/media/sandbox-color-picker.png) · [Windows tray menu](docs/media/sandbox-tray.png)

This is the actual **Display Studio**, shown with a sample music player. The upper preview shows what goes to the panel. The red box on the map below is the part of the desktop being copied. Drag the box to move it, or drag an edge to resize it.

[![Visionright's Panel area screen with the output preview, a draggable capture box, monitor settings and Start streaming button.](docs/media/studio-area.png)](docs/media/studio-area.png)

<details>
<summary>See the studio showing computer readings instead</summary>

[![The Telemetry screen in the same Windows app, with sample readings, the block picker and a preview labeled Demo Station.](docs/media/studio.png)](docs/media/studio.png)

</details>

## Is this my screen?

[<img src="https://www.thermalright.com/wp-content/uploads/2026/08/trofeo-vision-lcd-black.png" width="320" alt="Manufacturer photo of the slim black Thermalright Trofeo Vision LCD with its wide color display.">](https://www.thermalright.com/product/trofeo-vision-lcd-black/)

**Tested model: Thermalright Trofeo Vision 6.86-inch LCD.** The photo above is Thermalright's product image of the model, not a photo of the individual test unit. [More photos and the official specifications](https://www.thermalright.com/product/trofeo-vision-lcd-black/).

| What to check | Supported profile |
|---|---|
| Product | Thermalright Trofeo Vision LCD, 6.86-inch panel |
| Native image | `1280x480`, landscape, 8:3 |
| USB hardware ID | `VID_0416&PID_5302`, interface `MI_00` (`0416:5302`) |
| Protocol identity | `PM=128`, `SUB=1`; 37-byte input and 513-byte output HID reports |

In **Device Manager → device Properties → Details → Hardware Ids**, look for `HID\VID_0416&PID_5302&MI_00`. The ID alone is **not** enough: other panels can share it. Visionright checks the report sizes and the panel's identity before sending an image. With the studio and TRCC closed, `Visionright.exe --probe` runs that identity exchange without sending an image. If multiple interfaces match, run `Visionright.exe --panels` and pass the shown ID to `--probe`.

If you found this while looking for a **TRCC alternative**, **Thermalright Control Center**, **Trofeo Vision LCD Black**, **6.86 inch AIO LCD**, **USB PC case display**, **1280x480 sensor panel**, or **Windows USB LCD screen mirroring**, check the table above. The supported brand is **Thermalright**, not *Thermaltake* (sometimes typed “Thermalmake”). This is not a universal AIO display driver; no Thermaltake, other Thermalright model, or HDMI display support is implied.

## Run it

1. Download **Visionright.exe** using the red button above. Save it anywhere you can run apps. The red Visionright icon is part of the EXE, so desktop shortcuts use it too. No installer is needed.
2. Close TRCC and other software using the panel. Run `Visionright.exe` as a **standard user** on Windows x64 with .NET Framework 4.6.2 or later. Double-click its tray icon (possibly under **Show hidden icons**) to open the studio.
3. Choose **Panel area**, confirm the source monitor, then select **Start streaming**. Drag the capture rectangle onto the window you want to show. Use **Stop** to release the panel.

**Follow**, **Fit**, and **Fill** offer other ways to mirror the desktop. **Standalone** is optional: it requires a separately installed, compatible MttVDD display with a 1280x480 mode. **Video** can loop a local file or an embeddable YouTube video without audio; it requires Microsoft's WebView2 Runtime. See the [user guide](README.txt) for setup, troubleshooting and privacy.

**X** hides the studio without stopping a stream. Right-click the tray icon for **Start at Windows sign-in** (off by default) or **Exit Visionright**.

### Use two USB panels

With two supported Trofeo Vision panels plugged in, click **Choose USB screen** at the top right of Display Studio. Pick a USB ID with **Use as Panel 1** if there isn't one already, then select **Open as Panel 2** for the other device. Use the **USB screen** picker to switch between their controls without interrupting either stream. The studios and their tray icons show the panel number and a Windows device ID so you can tell identical models apart. Start one stream first to see which physical panel it drives. The primary tray icon's **USB panels** menu is an alternative way to select a screen.

Choose the source and press **Start streaming** in each studio independently. For example, put a dashboard on one and a video on the other. Panel 1 keeps your existing settings; a new Panel 2 starts in Telemetry and doesn't start a stream until you tell it to. Closing the second studio with **X** hides it; **Close second panel** in its tray menu stops it without stopping Panel 1. **Exit Visionright** in Panel 1's menu closes both. Sign-in startup opens the primary tray icon without starting either stream.

Use the same USB ports to keep device IDs stable on units without USB serial numbers. An unplugged panel is never replaced silently by the other one. If moving a panel changes its ID, reassign Panel 1 from **USB panels**, or open the new ID as Panel 2. The optional MttVDD-backed **Standalone** mode and interactive Windows Deck monitor stay on Panel 1; Panel 2 supports Deck in board-only mode.

In **Deck**, select any tile and choose **Web link** or **Live stat**. For a stat, pick a metric such as **GPU load**, **Dedicated GPU memory**, or **CPU load**, choose a color and select **Save tile**. Stats update about once a second on the preview and streamed panel; missing counters say **Unavailable**, not 0%. Pressing a stat selects it for editing. Web links keep their normal click-to-open behavior.

**Use Deck as a monitor.** Select **Deck** and click **Start streaming**. The studio opens the Windows Deck monitor automatically, including when you open the studio with Deck already selected. Under **Using the deck**, follow the named monitor and edge, then left-click a saved link. This requires a separately prepared, signed **MttVDD** output supporting 1280×480, not a touchscreen. If the studio says **Board only**, there is no mouse-accessible Deck monitor: use the studio buttons, or correct the Windows display setup and click **Retry deck monitor**.

Visionright uses an already extended Deck where Windows placed it. When attaching one, it restores the last usable edge; on first use it prefers a free spot below the main display. If that space is occupied, it finds another reachable edge without moving your other monitors. To choose another spot, move the Deck in **Windows Settings → System → Display** while it is open. [Setup and troubleshooting](README.txt).

## Build it yourself

Run `build.bat` from this checkout, or extract the [rc.15 source ZIP](https://github.com/Kryptographer/VISIONRIGHT/releases/download/v1.0.0-rc.15/Visionright-1.0.0-rc.15-source.zip) and run it there to build the published release. `build.cmd` compiles the EXE offline using the 64-bit .NET Framework C# compiler and the pinned WebView2 SDK inputs. `build.bat` also copies just the EXE to a temporary directory and runs its self-test, including studio initialization. The self-test uses frozen weather and market responses, so it makes no network calls. No USB panel, administrator session, NuGet restore or cloud credentials are required.

To check actual Video playback with an installed, current Microsoft Edge WebView2 Runtime, run `Visionright.exe --video-self-test docs\media\panel-tour.mp4 video-check-data` from the extracted source after building. This checks for changing, muted, decoded panel frames without opening USB; it uses a new disposable data folder. Delete `video-check-data` after the command exits. Neither the browser runtime nor .NET Framework is bundled or installed by Visionright.

The portable ZIP contains `SHA256SUMS.txt`; a separate release checksum list covers the downloads. To calculate a hash on Windows, run `Get-FileHash .\Visionright.exe -Algorithm SHA256` in PowerShell. A matching checksum detects corruption; it is **not** a substitute for a publisher signature. This distribution is **unsigned**. Do not disable Windows security protections to run it.

## Source and public reports

[Application code](src/) includes the studio, USB bridge and Windows display handling. [Dashboard designs](src/Designs/) and [embedded assets](src/Resources/) are separate from the [tests](tests/). The [vendored WebView2 SDK files](vendor/WebView2/) are the pinned inputs for the offline build, not the browser runtime. Their [license and notices](licenses/Microsoft.Web.WebView2/) accompany the source and downloads.

Issues and pull requests are public. For a bug report, share the Visionright version, Windows version, selected mode, steps to reproduce, and a redacted error message. Use sample tiles or the bundled video rather than uploading `settings.ini`, browser data, crash dumps, or a capture of your desktop. Keep real device identifiers, private links, tokens and local paths out of reports and test fixtures.

## Independence, license and risk

Visionright is an independent community project. It is **not affiliated with, authorized, sponsored, endorsed or supported by Thermalright**. Thermalright and other product names and marks belong to their respective owners and are used only to identify hardware or services. No vendor firmware, official display software or virtual display driver is included.

Original Visionright code is available under the [MIT License](LICENSE). Third-party software, assets and services retain their own terms; see [third-party notices and credits](THIRD-PARTY-NOTICES.md).

**Use at your own risk.** The software is provided **as is**, without warranty of any kind. To the fullest extent permitted by applicable law, its authors and contributors disclaim liability for damages arising from its use, including hardware or display issues, data loss, downtime and consequential damages. Nothing here excludes rights or liabilities that cannot lawfully be excluded. Start with non-sensitive content and a known-compatible device; do not rely on this display for safety-critical monitoring.
