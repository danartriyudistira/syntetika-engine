# Syntetika Engine 1.0.3-pre.27 — Windows packaging refresh (Windows x64)

Pre-release yang merapikan **cara aplikasi dipasang di Windows**. Build **Windows x64**
tersedia; DMG macOS terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Yang berubah

- **Aplikasi single-file**: 329 DLL managed (.NET, Avalonia, Nota.*) sekarang berada di dalam
  `Nota.App.exe`. Root instalasi turun dari **400 file / 367,6 MB** menjadi **20 file /
  154 MB**; native .NET dan VC++ tetap di root.
- **Launcher `Syntetika Engine.exe`**: nama dan ikon resmi untuk Start Menu, desktop, asosiasi
  `.syntetika`, dan menu folder `.nota`. Launcher meneruskan semua argumen ke `Nota.App.exe`.
- **Folder yang rapi**:
  - `visual\syntetika-visual.exe` — engine visual openVJ,
  - `tools\ffmpeg\` — FFmpeg, FFprobe, DLL, dan lisensi,
  - `licenses\` dan `docs\README.md`.
- **Installer default Program Files**: `C:\Program Files\Syntetika Engine` dengan satu prompt
  UAC. Halaman hak akses (atau `/CURRENTUSER`) tetap menawarkan instalasi per-user.
- **Menu folder `.nota` diperbaiki**: filter `AppliesTo` sekarang memakai
  `System.ItemNameDisplay:~=".nota"` (wildcard `*` tidak didukung AQS). Menu muncul hanya
  untuk folder berakhiran `.nota`; di Windows 11 tampil lewat **Shift+F10 → Show more options**.
- **Upgrade aman dari layout lama**: file flat 1.0.3 dibersihkan hanya jika layout lama benar-
  benar terdeteksi (`Nota.App.dll` di folder app). Folder tujuan yang dipilih pengguna tidak
  pernah ikut tersapu.
- Installer menutup app yang sedang berjalan sebelum mengganti file; uninstall menghapus folder
  instalasi tetapi mempertahankan `%APPDATA%\Syntetika Engine`.

## Pengujian

- Root instalasi baru: **20 file + docs/licenses/tools/visual**.
- Launcher diuji dengan project `.syntetika`, folder `.nota`, dan argumen ber-spasi; dua kali
  buka tetap satu instance.
- Video import memakai FFmpeg dari `tools\ffmpeg` (`available=True`, WAV diekstrak).
- Visual start dari `visual\syntetika-visual.exe`.
- Installer saat app berjalan: app ditutup, instalasi sukses.
- Upgrade dari layout lama: `old.dll`, visual/FFmpeg root, dan `createdump` dibersihkan.
- Folder custom berisi `keep.dll`/`keep.txt`: file pengguna tetap utuh.
- Uninstall: folder app hilang, profil tetap; install ulang berhasil.
- Shortcut, asosiasi `.syntetika`, dan menu `.nota` semuanya mengarah ke launcher.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
9001501d0eccce2086425f81f5356352214b40e8fb7c0779ce75aea6a93ce0c3  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
