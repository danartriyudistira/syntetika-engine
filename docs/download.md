# Download Syntetika Engine

The latest installers are on GitHub. **Syntetika Engine 1.0.2 is the latest release on Windows x64 and macOS Apple Silicon. 1.0.3 is a pre-release line: Windows x64 pre.25 and macOS arm64 pre.24. All 0.1.x versions are beta and unsupported.**

**[Syntetika Engine releases](https://github.com/danartriyudistira/syntetika-engine/releases/latest)**

| | |
|---|---|
| Latest macOS | **1.0.2** (`Syntetika-Engine-1.0.2-arm64.dmg`, 112 MB — macOS 12+, Apple Silicon) |
| Latest Windows | **1.0.2** (`Syntetika-Engine-Setup-1.0.2-x64.exe`, 110 MB — Windows 10/11 x64) |
| Pre-release macOS | **1.0.3-pre.24** (`Syntetika-Engine-1.0.3-arm64.dmg`, 112 MB — MIDI Session clips + touch mode + per-deck arrangements + Resync) |
| Pre-release Windows | **1.0.3-pre.25** (`Syntetika-Engine-Setup-1.0.3-x64.exe`, 110 MB — Pack & Compact + Cleanup + MIDI out) |

macOS 1.0.2 SHA-256: `b2ba322b7065c73937253dbf5a3ad4fb8ef7daebf5da6f7a1a1a559c17667736`
Windows 1.0.2 SHA-256: `5bd8e4ba441fad5ef059b94946cb7c16dcdc96c00ab0a6a8480b2defcbef3ddb`
macOS 1.0.3 pre-release SHA-256: `8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`
Windows 1.0.3 pre-release SHA-256: `73932669cc2d7dd40e4e93b113391bf00b84695c9cbcb45e36b904591860e8be`
Windows 1.0.3 pre-release SHA-256: `0be56b8bc95f82a78ec64e3c50ba641fc69a4c8bbf0cf0739281add9011ea631`

These hashes are optional: only the installer/DMG needs to be downloaded. The `.sha256` files are not separate assets.

## Demo project

**PetengRasa** is the audio demo project: 104 BPM in 3/4, eight tracks (four audio stems,
two instrument parts, two return effects), seven Session scenes with Follow Actions, a
264-beat Arrangement, and its openVJ visuals — all in one `.syntetika` file.

| | |
|---|---|
| Download | [`Syntetika-Demo-PetengRasa.syntetika`](https://github.com/danartriyudistira/syntetika-engine/releases/download/demo-peteng-rasa-v1/Syntetika-Demo-PetengRasa.syntetika) (637 MB) |
| Release | [Syntetika Demo Project — PetengRasa](https://github.com/danartriyudistira/syntetika-engine/releases/tag/demo-peteng-rasa-v1) |
| SHA-256 | `2aec41c351c68e1ee873343c83e3d13e7c6ed5029e5965c64da8a1e2509bd78d` |
| Requires | Syntetika Engine 1.0.2 or newer |

The audio is inside the file — there is no separate sample folder to copy. Open it with
**File → Open** (or double-click), then press Play or launch a Session scene. Verify the
download if you like:

```sh
shasum -a 256 Syntetika-Demo-PetengRasa.syntetika
```

The other demo — **Ink Industrial**, synth-only and reproducible from the repository — lives
in [`demo/`](../demo) and is built with `scripts/make-demo.sh`.

## Install on Windows

1. Download `Syntetika-Engine-Setup-1.0.2-x64.exe` (stable) or
   `Syntetika-Engine-Setup-1.0.3-x64.exe` (pre-release) from the release.
2. (Optional) Verify the download (PowerShell):

   ```powershell
   Get-FileHash .\Syntetika-Engine-Setup-1.0.2-x64.exe -Algorithm SHA256
   ```

3. Run the installer. It installs **per user** (no administrator prompt) into
   `%LOCALAPPDATA%\Programs\Syntetika Engine` and adds Start Menu and desktop shortcuts.
   Choosing "install for all users" on the privileges page uses `Program Files` instead.
4. Launch **Syntetika Engine** from the Start Menu.

The package is self-contained: .NET, the Visual C++ runtime and FFmpeg are bundled, so the
PC needs nothing installed beforehand.

### SmartScreen

The installer is **not code-signed yet** (no certificate on the build machine). Windows may
say "Windows protected your PC". Choose **More info → Run anyway**. A new build installed
over an old one keeps projects and settings.

### Open a project

`.syntetika` projects are single files: double-click one, or use **File → Open** in the app.
An older `.nota` project folder opens from **File → Open** too and migrates on **Save As**;
Windows opens a folder in Explorer, so right-click it and choose **Open with Syntetika Engine**
(added by the installer).

### Uninstall

Settings → Apps → **Syntetika Engine** → Uninstall (or the Start Menu entry). Projects and
settings in `%APPDATA%\Syntetika Engine` are kept.

## Install on macOS

1. Download the `.dmg` from the release.
2. (Optional) Verify the download:

   ```bash
   shasum -a 256 Syntetika-Engine-1.0.2-arm64.dmg
   ```

3. Open the image and drag **Syntetika Engine** onto **Applications**.
4. Launch it.

### Gatekeeper

The current DMG is **ad-hoc signed, not notarized** (no Developer ID certificate on the build
machine). On another Mac, macOS may say the app is from an unidentified developer. Approve it
once:

- Right-click the app in Finder → **Open** → **Open**, or
- System Settings → Privacy & Security → **Open Anyway**.

Notarization is not planned for now; the build stays ad-hoc. The signing/notary scripts are
kept in [release.md](release.md) for when a Developer ID becomes available.

## What's inside

Nota is the DAW host; `syntetika-visual` (openVJ) runs beside it — in
`Contents/Helpers` on macOS, in the app folder as `syntetika-visual.exe` on Windows.
FFmpeg ships with both, so video clips carry their sound. Session clips carry visuals; the
DAW's transport, launches and master audio drive the picture.

Frame sharing is platform-specific: **Syphon** on macOS, **Spout** output on Windows
(Settings → Output, off by default, sender name "Syntetika Engine"). Spout *input* is not
available on Windows yet. Everything else in the Windows build — audio, visuals, mapping,
projection output, audio-reactive parameters — is the same.

First launch creates the profile:

- macOS: `~/Library/Application Support/Syntetika Engine` (an older `NotAopenVJ` profile is
  copied once, without deleting the original).
- Windows: `%APPDATA%\Syntetika Engine`.

## Staying up to date

The self-updater is disabled on purpose: it would replace this fork with a stock Nota release.
Install a new build over the old one; projects and settings stay in the profile folder.

## Older builds

All releases: <https://github.com/danartriyudistira/syntetika-engine/releases>
