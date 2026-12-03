# Syntetika Engine 1.0.3-pre.38 — macOS dropout fix (Apple Silicon)

Build **macOS arm64** lanjutan dari **1.0.3-pre.37**. Rilis ini memperbaiki audio dropout
pertama saat memutar project besar dengan banyak clip warped. **Windows x64 pre.36 tetap
build Windows terbaru; 1.0.2 tetap rilis stabil terbaru.**

## Yang diperbaiki

- **Audio dropout pada Play pertama.** Project load menunda pembuatan cache warp. Dulu clip
  yang belum punya cache menjalankan live stretcher di audio thread; project seperti
  `LiveORASIS` (90 clip warped) menjalankan 90 stretch realtime dalam blok pertama, melewati
  deadline device, dan menaikkan hitungan dropout.
- Sekarang live stretcher hanya dipakai untuk cache yang **stale** (misalnya setelah BPM
  berubah). Clip yang belum punya cache tetap diam sampai background build memasangnya —
  sesuai perilaku “preparing warped clips” yang sudah ada.
- Background warp builder berjalan dengan **utility QoS** dan memproses potongan 4096 frame
  dengan jeda 1 ms, sehingga tidak menahan core/bandwidth audio saat playback.

## Pengujian macOS

- `LiveORASIS.syntetika`: Play pertama **0 xrun** (sebelumnya selalu +1); transport berjalan
  normal, DSP load sekitar 4–13%.
- `--tempo`, `--tempo-live`: **PASSED**.
- `--midi-out`, `--midi-learn`, `--midi-part`, `--midi-source`: **PASSED**.
- `--compact`, `--cleanup`, `--controllers`, `--session-resync`, `--track-monitor`: **PASSED**.
- `--perf` dijalankan sendiri: **PASSED**.
- MIDI hardware nyata: **JT-4000 MICRO** terdeteksi sebagai input; note masuk ke engine.
- Syphon dikonfirmasi berjalan di mesin uji.
- DMG diverifikasi: signature ad-hoc valid, bundle version 1.0.3.

Catatan: full smoke bisa gagal di gate performa saat Chrome/Spotlight sedang sibuk; gate itu
sensitif beban dan lolos saat dijalankan sendiri.

## Batasan

- Apple Silicon, macOS 12+.
- Build **ad-hoc signed, belum notarized**. Di Mac lain, buka lewat **right-click → Open**
  atau **System Settings → Privacy & Security → Open Anyway**.
- Clip warped pada project besar bisa terdiam sebentar setelah dibuka sampai cache selesai
  dibuat; status bar menampilkan progresnya.
- Fitur installer Windows (shell extension, launcher, layout `engine\`) tidak berlaku di macOS.

## Instalasi macOS

1. Unduh `Syntetika-Engine-1.0.3-arm64.dmg` (117.498.112 byte).
2. Buka DMG, drag **Syntetika Engine** ke **Applications**.
3. Buka app; jika Gatekeeper menolak, right-click → **Open**.

## Checksums

```
c86d57d0d5f585dcb2be8377431807e8bb6147fbafe7a8f274c13e5e48e9c798  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows pre.36 tetap:
`61ce12e88171ae05656253b9a92887fff8a816964cbf9b54dfb7d3d906714a2c  Syntetika-Engine-Setup-1.0.3-x64.exe`
