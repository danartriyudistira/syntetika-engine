<p align="center">
  <img src="assets/icons/logo.png" alt="Syntetika Audio" width="128" height="128">
</p>

<h1 align="center">Syntetika Audio</h1>

<p align="center">
  <b>The audio workstation inside Syntetika Engine.</b><br>
  A fork of <a href="https://github.com/nota-daw/nota">Nota</a> by Egor Khindikaynen,
  with Syntetika's product identity and audiovisual integration.
</p>

<p align="center">
  <a href="https://syntetikaproject.github.io/#engine">Website</a> ·
  <a href="https://github.com/danartriyudistira/syntetika-engine">Syntetika Engine</a> ·
  <a href="https://github.com/danartriyudistira/syntetika-engine/releases">Releases</a>
</p>

## What this is

Syntetika Audio is the audio half of **Syntetika Engine**, a live audio-visual workspace.
It is the same source that Engine vendors under `src/nota`: the standalone app and the
product share the code, and only the identity differs.

| Build | Name | Data folder | MCP |
|---|---|---|---|
| Standalone | Syntetika Audio | `%APPDATA%\Syntetika Audio` | 3911 |
| Inside Engine | Syntetika Engine (`SYNTETIKA_PRODUCT=1`) | `%APPDATA%\Syntetika Engine` | 3910 |

The visual half is [`syntetika-visual`](https://github.com/danartriyudistira/syntetika-visual)
(an openVJ fork). Engine combines both; this repository stays focused on audio.

## Features

Inherited from Nota:

- **Three views** — Arrangement timeline, Session clip grid, and Modular signal graph.
- **Instruments and effects** — around 35 built-in devices, plus VST3 (and AU on macOS).
- **MIDI and automation** — piano roll, MIDI learn, hardware controllers, gamepad,
  phone as a controller.
- **Audio** — recording, import, warp/time-stretch, per-clip envelopes.
- **Export** — master or stems to WAV, true-peak normalize and dither.
- **Themes** — Studio and Ember looks, classic look, custom themes.
- **Optional local MCP server** for AI-assisted work in the open project.

Syntetika additions:

- Product identity (name, data folder, icon, window title) for the standalone app and
  for the combined product.
- The `.syntetika` project container and the visual bridge that launches and syncs the
  visual engine when running inside Syntetika Engine.

## Build from source

Requirements: .NET SDK 10, CMake 3.24+, Ninja, and Visual Studio 2022 Build Tools on
Windows (or the platform equivalents).

```powershell
# Windows
scripts/build-win.ps1
dotnet run --project src/managed/Nota.App
```

```bash
# macOS / Linux
scripts/build.sh          # macOS
scripts/build-linux.sh    # Linux
dotnet run --project src/managed/Nota.App
```

See [`BUILD.md`](BUILD.md) for prerequisites, the native engine build, and packaging.

Native names such as `Nota.App.exe`, `nota_engine.dll`, `nota-scanworker.exe` and the
`Nota.*` namespaces are inherited from Nota. The product identity is `Syntetika Audio`;
the standalone installer is not published yet, so build from source for now.

## Version

- Product version: **1.0.3** (`Branding.ProductVersion`)
- Upstream engine version: **0.60.4** (`VERSION`)

## License and attribution

Licensed under **AGPL-3.0-only** — see [`LICENSES/`](LICENSES/) for the terms and
[`LICENSES/third-party.md`](LICENSES/third-party.md) for the dependency register.

Syntetika Audio is based on **Nota** by **Egor Khindikaynen (Ambertape)**. The original
copyright and license notices are kept. Nota and Syntetika are separate projects; this
fork is not affiliated with or endorsed by the Nota project.
