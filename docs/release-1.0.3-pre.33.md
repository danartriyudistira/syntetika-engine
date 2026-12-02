# Syntetika Engine 1.0.3-pre.33 — video/audio sync fixes (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.32**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Perbaikan sync video + audio

- **Warp/trim audio kini membawa video ke titik yang benar.** `vizSlotTiming` sekarang
  mengirim `sourceSecs` (durasi sumber yang dicakup window) dan menghitung `start` dari
  window warp, bukan dari `SourceOffsetFrames` mentah. Sebelumnya audio yang di-warp atau
  di-trim mulai dari 0 detik di video, dan video memakai durasi timeline sehingga bisa
  loop lebih awal.
- **Varispeed/pitch ikut tersinkron.** Video memakai durasi sumber, lalu direntangkan ke
  panjang beat audio. Audio yang diperlambat tidak lagi membuat video loop dua kali;
  video ikut melambat.
- **Beat sync pecahan tidak lagi dibulatkan.** Panel OpenVJ menampilkan nilai asli
  (mis. `52.5` beat); toggle sync tidak lagi mengubah loop 52.5 beat menjadi 1 beat.
- **Speed dinonaktifkan saat Beat Sync aktif**, karena beat sync yang menentukan timing.
- **Stepper Length di clip editor** memakai jalur yang sama dengan drag edge
  (`ResizeAudioClip`): memendekkan trim, dan merentangkan lewat warp bila melebihi sumber.

## Perbaikan installer

- **Explorer tidak lagi perlu ditutup untuk update shell handler.** `CloseApplicationsFilter`
  tidak menyertakan DLL, dan `SyntetikaShell.dll` yang sedang dipakai di-rename ke samping
  sebelum `[Files]`. Update tidak gagal/abort hanya karena Explorer memegang DLL itu.
- `DeinitializeSetup` memanggil `EnsureShellRestarted`, jadi shell juga dipulihkan bila
  instalasi dibatalkan/di-rollback.
- File `SyntetikaShell.old*.dll` dibersihkan pada update berikutnya setelah Explorer
  restart/reboot.

## Pengujian

- Video 30 detik diimpor ke slot audio: `[sync] ... beats=52.5 start=0s source=30s`.
- Audio di-warp (marker 0/10/20/30 s, trim 20..40 beat): hasil
  `[sync] ... beats=20 start=10s source=10s` — video mulai di 10 s dan memakai 10 s sumber.
- `--clipeditor` **PASSED** (termasuk source/beat map setelah `WarpMarkers` dipindah ke
  Application).
- Instalasi saat `SyntetikaShell.dll` lama masih terkunci: **exit 0**, taskbar tetap hidup,
  DLL baru terpasang.
- Root instalasi normal tetap 19 file; file `.old` hanya sisa update yang menunggu reboot.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
66ee19ef0036d24a1def84ebf62cdc7d05e3b4a6f378706e53d4117e70223fa5  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
