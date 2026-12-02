# Syntetika Engine 1.0.3-pre.28 — engine folder & installer cleanup (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.27** yang merapikan sisa file native di root instalasi.
Build **Windows x64** tersedia; DMG macOS terbaru tetap **1.0.3-pre.24**.
**1.0.2 tetap rilis stabil terbaru.**

## Yang berubah

- **Engine native pindah ke `engine\`**: `nota_engine.dll` dan `nota-scanworker.exe` sekarang
  berada di `engine\`, bukan lagi di root. Root instalasi tinggal **18 file** — hanya
  `Nota.App.exe`, launcher, native .NET/VC++, dan file uninstall.
- **Resolver native**: `NotaEngine` memakai `NativeLibrary.SetDllImportResolver` yang mencari
  `engine\nota_engine.dll` lalu fallback ke root. Build dev dan bundle macOS tetap jalan.
- **Scanner plugin**: `PluginScan` mencari `engine\nota-scanworker.exe` lalu fallback ke root.
- **Upgrade bersih**: installer menghapus salinan lama `nota_engine.dll`,
  `nota-scanworker.exe`, dan `createdump.exe` di root sebelum dan sesudah penyalinan file.
  File yang masih terpakai saat instalasi dibersihkan di `ssPostInstall`.
- **Pembersihan layout lama tetap terpandu**: sapuan `*.dll` hanya berjalan saat layout 1.0.3
  lama benar-benar terdeteksi (`Nota.App.dll`), jadi folder tujuan pilihan pengguna aman.

## Pengujian

- Instalasi all-users ke `C:\Program Files\Syntetika Engine` via UAC: **exit 0**.
- Root instalasi: **18 file**, tanpa `nota_engine.dll` liar.
- `engine\nota_engine.dll` + `engine\nota-scanworker.exe` ada.
- Aplikasi start dari Program Files, project `demo` terbuka, engine audio **48 kHz**.
- Visual engine start dari `visual\syntetika-visual.exe`.
- FFmpeg dipakai dari `tools\ffmpeg`.
- Menu folder `.nota` (HKLM) hanya muncul untuk folder berakhiran `.nota`.
- Smoke test `--midi-loop` PASS dengan `nota_engine.dll` di `engine\`.
- Asosiasi `.syntetika`, shortcut Start Menu, dan uninstall entry mengarah ke launcher.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
f2f9b5de66b5891c05880532b18183694183e089ec3fe2616a4defce0d0debb2  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
