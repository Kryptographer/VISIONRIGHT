# Third-party notices and credits

The project license applies to original Visionright code. It does not relicense other people's software, data, trademarks or online services.

The standalone binary includes the project license, this document, the asset provenance and the complete unmodified Microsoft SDK license and notice. Run `Visionright.exe --licenses` to read them without the source or ZIP.

| Component | How Visionright uses it | Terms / credit |
|---|---|---|
| [Microsoft Edge WebView2 SDK](https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.4370.26) | The EXE embeds the managed Core assembly and x64 native loader. The Edge WebView2 Runtime itself is not included. | Copyright Microsoft Corporation. Keep the unmodified [license](licenses/Microsoft.Web.WebView2/LICENSE.txt) and [notices](licenses/Microsoft.Web.WebView2/NOTICE.txt) with source and binary redistributions. |
| [Pixel Art Atlas](https://huggingface.co/datasets/Angais/pixel-art-atlas-1.4m) | A small selection of embedded images. | Credit: Angais. CC0 1.0 to the extent of the publisher's rights. [Record IDs, generation provenance and qualifications](DATA-SOURCES.txt). |
| [Three.js 3D Scenes v2](https://huggingface.co/datasets/ccore/ThreeJS-3D-Scenes-v2) | Three scene descriptions used as references; no dataset JavaScript or Three.js runtime is bundled. | Credit: CCORE. [Source records and full MIT notice](DATA-SOURCES.txt). |

**Protocol references.** Thanks to [Sandjab/Trofeo](https://github.com/Sandjab/Trofeo/blob/main/docs/PROTOCOL.md) and [Lexonight1/thermalright-trcc-linux](https://github.com/Lexonight1/thermalright-trcc-linux/blob/main/doc/PROTOCOL_USBLCDNEW.md) for publicly documenting the display protocol. Visionright supplies its own Windows HID implementation; neither project's executable nor vendor firmware is distributed.

**Optional, not bundled.** [VirtualDrivers' Virtual Display Driver](https://github.com/VirtualDrivers/Virtual-Display-Driver) can provide the separately prepared MttVDD output for Standalone and the interactive Deck monitor. Microsoft Windows, .NET Framework and system fonts are provided by the user's operating system. YouTube playback uses the [official IFrame Player API](https://developers.google.com/youtube/iframe_api_reference); network access, service terms and the video's embedding permissions apply.

**Additional references.** [claude-motion](https://github.com/whaleyxbt/claude-motion) and [teardown](https://github.com/elvarofficial/teardown) informed original display logic. Neither project nor its runtime, fonts, sound or models is distributed here.

Mentioning a product, author or project is attribution, not an endorsement or affiliation. Keep these notices, `DATA-SOURCES.txt` and `licenses/` with redistributions.
