# About these previews

The [desktop](sandbox-desktop.png), [Deck window](sandbox-deck.png), [Windows color dialog](sandbox-color-picker.png) and [tray menu](sandbox-tray.png) are real captures from disposable, offline Windows Sandbox sessions. The full desktop is uncropped; the other images are native-resolution crops. The tile labels and URLs were configured for this demonstration, not taken from anyone's settings. The panel was not connected and no USB stream was started.

The [mixed board](sandbox-board-stats.png) shows live readings from a fresh guest, not simulated sensor values. The GPU tile was added using the studio's **Live stat** editor. The guest had networking disabled; **Unavailable** is the actual network counter state in this capture.

The earlier `studio.png` and `studio-area.png` images show the Windows controls from Visionright `v1.0.0-rc.1`. Their monitor label, window content, panel frames and sensor readings are examples; no user's desktop, saved settings or personal video was captured. The red logo uses the same geometry as the app's own mark in [`ConsoleStyle.cs`](../../src/ConsoleStyle.cs).

The [panel tour](panel-tour.mp4?raw=true) is a silent 24-second sequence made for this project. The display bezel is an illustration. The desktop, workspace and video are generated examples. The telemetry and clock frames come from the release's native renderer with a fixed set of sample readings. The clock example lives under **Telemetry**, not on a separate mode tab. A [static contact sheet](panel-stills.jpg) shows the same sequence without motion.

The short showcase format was informed by [brag](https://github.com/latent-spaces/brag). The media was rendered locally; no music, templates, hosted video service or runtime from that project is included. The external model photograph on the main README is hosted by [Thermalright](https://www.thermalright.com/product/trofeo-vision-lcd-black/) and is not included in this repository or covered by its software license.

The [live designs sheet](live-designs.jpg) shows four of the weather, radar and market designs at 75% size. It is rendered by the app's native renderer from frozen, hand-built sample responses (the New York place, watchlist and prices are examples) with one NOAA RIDGE radar loop captured on 27 November 2026 for the Upton, New York area. NOAA radar images are US Government works. It is a preview, not a screenshot of a live session, and it contains no one's saved settings.
