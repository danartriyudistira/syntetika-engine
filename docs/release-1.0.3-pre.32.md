# Syntetika Engine 1.0.3-pre.32 — custom visual resolution (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.31**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Yang berubah

- **Custom resolution di openVJ**: buka **Settings → Output** (Ctrl+,), isi **Width** dan
  **Height**, lalu **Apply**. Nilai langsung diterapkan ke komposisi dan renderer.
- Batas aman: lebar **160–7680**, tinggi **90–4320**, dibulatkan ke angka genap. Adaptive
  render scale tetap bekerja di atasnya, jadi visual yang berat masih bisa menurunkan
  resolusi internal sementara tanpa mengubah ukuran komposisi.
- Resolusi disimpan sebagai bagian dari komposisi visual project; saat project dibuka lagi,
  ukurannya ikut kembali. Project baru memakai ukuran yang sedang aktif.
- Status bar dan label komposisi langsung menampilkan ukuran baru (`1920 × 1080`), dan
  preview/output memakai tekstur dengan ukuran tersebut.

## Pengujian

- `OPENVJ_RESOLUTION_TEST=1920x1080` pada binary instalasi: log
  `openVJ: resolution 1920x1080`; label komposisi dan status bar berubah ke 1920 × 1080.
- Snapshot **Settings → Output** dari binary instalasi menampilkan baris **Resolution**
  dengan field `1920` × `1080` dan tombol **Apply**.
- Root instalasi tetap 19 file; `engine\`, `visual\`, `SyntetikaShell.dll`, taskbar/Explorer
  tetap sehat setelah instalasi.

## Catatan performa

Performance mode tidak berubah: **View → Visual Performance** (Auto / Eco / Balanced /
Quality). Pada mesin ini Auto memilih Eco (30 fps, preview 15). Custom resolution mengatur
ukuran komposisi, bukan target FPS.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
68ec58f4f47bf7f0451edc99c9f50d0b26c2f2c78b8b12a9a7715236c748f8bb  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
