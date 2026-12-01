# Syntetika Engine 1.0.3-pre.26 — OpenVJ switch crash fix (Windows x64)

Pre-release perbaikan untuk jalur **1.0.3**. Build **Windows x64** tersedia; DMG macOS
pre.26 menyusul (macOS terbaru tetap **1.0.3-pre.24**). **1.0.2 tetap rilis stabil terbaru.**

## Perbaikan

- **Switch ke OpenVJ gagal terus** — tombol **Switch to OpenVJ** menyembunyikan Nota, lalu
  engine visual crash saat mengompilasi shader Ghost Arcade bawaan. Di DX12/FXC, loop
  raymarch 48–90 iterasi yang memakai texture sampling dicoba di-unroll, FXC menolak
  (`error X3511`), wgpu mem-panic pada pipeline yang gagal, engine restart, dan Nota kembali
  setelah timeout 6 detik. Tujuh shader terdampak: **AR-DisplacementSphere, AR-Ferrofluid,
  AR-FrequencyTerrain, AR-GeodesicBloom, AR-MobiusStrip, AR-SDFMorph, AR-WaveformHelix**.
- **Loop dibuat dinamis** (`int maxSteps = N - int(fract(TIME))`) sehingga FXC tidak lagi
  meng-unroll; hasil visual tetap sama.
- **Kompilasi per efek tidak lagi mematikan engine**: pipeline dibuat di dalam error scope
  **Validation + Internal**; shader yang gagal menjadi compile error efek itu saja dan
  dilewati, sedangkan komposisi lain tetap render.
- **Safety net**: engine memasang handler *uncaptured GPU error* yang mencatat error dan
  melanjutkan, bukan panic.
- Hasilnya: switch Nota → OpenVJ bertahan, engine visual tetap hidup, dan tidak ada GPU error
  di log; efek AR tetap tampil.

## Pengujian

- Windows: native + openVJ + managed build **0 error**.
- Switch diuji lewat UI Automation pada build terinstal: Nota tersembunyi, engine visual
  hidup, log tanpa `invalid`/`GPU error`/`panic`.
- `--cleanup`, `--midi-learn`, `--compact`, `--midi-out` tetap **PASSED** (dari pre.25).
- macOS pre.26: menyusul di build Mac.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer (tanpa hak admin), lalu buka **Syntetika Engine** dari Start Menu.
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
c7a898fdfe0c10a29a4db92388344c07f0f119bdbdf8410f92dcf60f0a9aa94a  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
