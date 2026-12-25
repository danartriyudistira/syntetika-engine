# Syntetika Engine 1.0.3-pre.39 — macOS performance & latest visual (Apple Silicon)

Snapshot pre-release tahap ini. Build **macOS arm64** ini menggabungkan seluruh perubahan
sejak **1.0.3-pre.38**: rebrand komponen, fitur openVJ terbaru, perbaikan identitas macOS,
dan optimasi memori/CPU untuk project besar. **Windows x64 pre.36 tetap build Windows
terbaru; 1.0.2 tetap rilis stabil terbaru.**

## Yang baru sejak pre.38

### macOS

- **Identitas produk diperbaiki** — build macOS mengenali helper
  `Contents/Helpers/syntetika-visual`, sehingga tetap memakai nama **Syntetika Engine**,
  folder data `~/Library/Application Support/Syntetika Engine`, MCP port 3910, dan data
  lama tetap terbaca.
- **Sample audio dibagikan per path** — file WAV yang sama tidak lagi di-decode ulang untuk
  setiap clip/slot. Project uji 35 scene turun dari footprint **±7,6 GB** menjadi **±1,6 GB**
  saat load dan **±3,0 GB** setelah warp cache selesai; buka project turun dari ±15 detik
  menjadi ±4,5 detik.
- **Warp cache builder** berjalan penuh saat transport berhenti dan baru di-throttle saat
  audio playing. Persiapan 112 clip warped selesai sekitar **30 detik**.
- **UI idle** di-refresh 4 Hz saat transport berhenti; window tersembunyi tidak ikut
  di-render. CPU idle turun dari sekitar **70%** menjadi **±11%**.
- **Media visual diserap ke bundle saat save** — gambar/video dengan path absolut disalin
  ke `visuals/media` dan path diubah menjadi relatif. Project tidak lagi bergantung pada
  file di luar container.

### Visual / openVJ

- **Kompilasi pipeline ISF di worker thread** — shader HTML/ISF berat tidak lagi memblokir
  render thread.
- **Preview dan Play terpisah**, **launch quantization** (Instant, 1 beat, 1 bar, 2/4/8
  bar), **reverse playback**, **in/out/cue**, **opacity per clip**, dan **MIDI mapping per
  slot**.
- Komposisi tersimpan sebagai project `.syntetika`; import Resolume tetap didukung.
- Komponen dipisah ke `syntetika-audio` dan `syntetika-visual` dengan pin di
  `components.json`.

### Package & identity

- Ikon berbeda untuk **Syntetika Audio** dan **Syntetika Engine**; mark hijau Syntetika
  dipulihkan untuk launcher/installer Engine.
- Script `bundle-mac.sh` dan `package-dmg-syntetika.sh` mendukung override
  `SYNTETIKA_APP_NAME` / `SYNTETIKA_BUNDLE_ID`.

## Pengujian

- Full smoke test: **PASSED**.
- Unit test openVJ `viz` (GC media + absorb media): **2 PASSED**.
- Project `LiveORASIS`: dibuka **0 warning**, engine **48 kHz**, **0 xrun**.
- Visual memuat **10/10 media** (2 video + 8 gambar), tidak ada `media failed`.
- Container project: 17/17 audio sample dan 10/10 media visual ada; tidak ada referensi
  absolut/hilang.
- Performa Mac: footprint ±1,6 GB → ±3,0 GB setelah cache; CPU idle ±11%.
- DMG diverifikasi: signature ad-hoc valid, bundle version 1.0.3.

## Batasan

- Apple Silicon, macOS 12+.
- Build **ad-hoc signed, belum notarized**. Di Mac lain, buka lewat **right-click → Open**
  atau **System Settings → Privacy & Security → Open Anyway**.
- Ini snapshot pre-release; pengujian visual manual (Syphon, video, HTML shader) tetap
  disarankan sebelum dipakai pertunjukan.
- Fitur installer Windows (shell extension, launcher, layout `engine\`) tidak berlaku di
  macOS.

## Instalasi macOS

1. Unduh `Syntetika-Engine-1.0.3-arm64.dmg` (118.305.921 byte).
2. Buka DMG, drag **Syntetika Engine** ke **Applications**.
3. Buka app; jika Gatekeeper menolak, right-click → **Open**.

## Checksums

```
58a65ae17ef316f87669cc68378eea995654993cbdf81ebda57414c6a888a55d  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows pre.36 tetap:
`61ce12e88171ae05656253b9a92887fff8a816964cbf9b54dfb7d3d906714a2c  Syntetika-Engine-Setup-1.0.3-x64.exe`
