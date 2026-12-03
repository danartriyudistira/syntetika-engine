# Syntetika Engine 1.0.3-pre.37 — macOS build (Apple Silicon)

Build **macOS arm64** pertama sejak **1.0.3-pre.24**. DMG ini membawa seluruh perubahan
1.0.3 yang sebelumnya hanya tersedia di jalur Windows (pre.25–pre.36), ditambah perbaikan
MIDI dan Settings terbaru. **Windows x64 pre.36 tetap build Windows terbaru; 1.0.2 tetap
rilis stabil terbaru.**

## Yang baru sejak pre.24 macOS

- **File → Pack & Compact Project…** — pemadatan project `.syntetika` ala Blender: versi
  sekarang + versi berbintang dipertahankan, versi lama dibuang, audio/state yang hanya
  dipakai versi lama dihapus, dan audio current opsional ditulis sebagai **24-bit PCM**
  (~25% lebih kecil, transparan untuk playback). Diproses di salinan sementara yang
  diverifikasi lalu menggantikan container. PetengRasa: **670 MB → 143 MB**.
- **Settings → Cleanup** — working copy, staging, log, cache visual/analisis, cache Chrome
  Touch mode, dan render drum-kit/Mosaic/Grain. Hanya data aman/regenerable yang dihapus;
  snapshot crash, model AI dan folder Projects tidak disentuh.
- **Settings → MIDI: MIDI outputs** — daftar synth hardware/port virtual/output controller,
  jumlah track yang di-route, tombol **Test note** (C4, channel 1), dan **Refresh**.
- **MIDI Learn diperbaiki** — note source memicu setiap tekan; mapping mengikuti track id
  stabil, bukan posisi; pending Learn dibersihkan saat project berganti.
- **MIDI out eksternal** — stop/ganti clip Session, mute/solo, atau hapus track mengirim
  all-notes-off ke synth hardware; tidak ada lagi note menggantung.
- **Touch Scenes** — sel mengikuti sumbu lane (target 8 lane), tidak mengecil karena banyak
  scene; dua sumbu scroll dengan header/Stop pinned. Pill **− / +** mengatur ukuran sel
  (44–320 px) dan diingat per perangkat.
- **Session track drag** — tukar urutan track dengan men-drag header.
- **openVJ** — impor shader HTML/Shadertoy-style, resolusi output custom/fixed, perbaikan
  sinkronisasi video/audio untuk clip trim/warp/varispeed, media clip fit, dan perbaikan
  crash shader.
- **Second launch** — menjalankan app yang sudah terbuka sekarang memunculkan jendelanya,
  termasuk saat membuka project dari Finder.
- **`.syntetika` document type macOS** — ikon project dan double-click membuka project.
- **Visual toolbar key** dan hook profiling visual.

## Pengujian macOS

- Native engine + `syntetika-visual` (Rust/Metal) + managed app: build **0 error**.
- Full smoke test: **PASSED**.
- `--midi-out`, `--midi-learn`, `--compact`, `--cleanup`, `--controllers`: **PASSED**.
- Aplikasi start dengan engine audio **48 kHz**; project `PetengRasa.syntetika` terbuka
  **0 warning**; visual engine connect dan mengirim layout 8 track / 7 scene.
- DMG diverifikasi: signature ad-hoc valid, bundle version 1.0.3.

## Batasan

- Apple Silicon, macOS 12+.
- Build **ad-hoc signed, belum notarized**. Di Mac lain, buka lewat **right-click → Open**
  atau **System Settings → Privacy & Security → Open Anyway**.
- Ini build uji pre-release; fitur visual baru belum diuji untuk semua shader/video.
- Fitur installer Windows (shell extension, launcher, layout `engine\`) tidak berlaku di macOS.

## Instalasi macOS

1. Unduh `Syntetika-Engine-1.0.3-arm64.dmg` (117.500.872 byte).
2. Buka DMG, drag **Syntetika Engine** ke **Applications**.
3. Buka app; jika Gatekeeper menolak, right-click → **Open**.

## Checksums

```
8da1e7f034690b43557e0dc21ddbffa0ec045fbf9d6238b64e41cc2fa9aee121  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows pre.36 tetap:
`61ce12e88171ae05656253b9a92887fff8a816964cbf9b54dfb7d3d906714a2c  Syntetika-Engine-Setup-1.0.3-x64.exe`
