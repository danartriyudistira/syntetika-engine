# Syntetika Engine 1.0.3-pre.31 — emergency visual hotkey (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.30**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Yang berubah

- **Hotkey darurat global**: **Ctrl+Alt+Shift+Esc** langsung keluar dari fullscreen dan
  menyembunyikan output visual, bahkan saat jendela output yang memegang fokus dan menutupi
  desktop. Kalau kombinasi itu sudah dipakai aplikasi lain, engine mencoba
  **Ctrl+Alt+Shift+F12** dan menulis pilihan yang aktif ke log.
- Hotkey dipasang oleh proses `syntetika-visual` lewat `RegisterHotKey` pada thread pesan
  Windows; timer Slint memeriksa permintaan setiap 150 ms lalu menjalankan jalur
  `show(false)` yang sama dengan tombol tutup output. Host Nota tetap menerima status
  `output_shown(false)`.
- Perbaikan pre.30 tetap ada: installer menyalakan Explorer kembali setelah Restart Manager
  menutupnya.

## Pengujian

- Registrasi hotkey: log `emergency hotkey Ctrl+Alt+Shift+Esc hides the output`.
- Output ditampilkan fullscreen lewat host Nota (`output window shown`), lalu hotkey dikirim:
  `output window hidden`, proses visual tetap hidup.
- Diuji dari binary publish **dan** dari instalasi `C:\Program Files\Syntetika Engine`.
- Root instalasi tetap 19 file; `engine\`, `SyntetikaShell.dll`, `visual\`, `tools\ffmpeg`
  lengkap; taskbar/Explorer tetap hidup setelah instalasi.

## Cara pakai

Saat output visual menutupi layar:

1. Tekan **Ctrl+Alt+Shift+Esc**.
2. Output kembali ke mode jendela dan disembunyikan; Nota tetap berjalan.
3. Tampilkan lagi lewat **View → Visual Output**.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
fbdb8b2393e61b805fc5d8e1030a9185479c690a65fd6b6e80bbb60ad343217e  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
