# Syntetika Engine 1.0.3-pre.35 — fixed output resolution (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.34**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Masalah

Resolusi output berubah-ubah karena **adaptive render scale** menurunkan ukuran render
internal saat frame lambat. Di GPU terintegrasi, scale bisa turun sampai **12,5%**
(mis. 720p menjadi 160×90), jadi kualitas terlihat bagus sebentar lalu turun lagi.

## Perbaikan

- **Setting baru: Settings → Output → Adaptive render scale.**
  - **On** (default): perilaku lama, resolusi internal turun saat visual berat.
  - **Off**: resolusi output **selalu sama** dengan resolusi komposisi; FPS boleh turun,
    tetapi kualitas tidak berubah-ubah.
- Pilihan disimpan di `preferences.json` (`fixed_output`), jadi tetap setelah restart.
- Di mesin ini `fixed_output` sudah diaktifkan. Ubah lewat switch bila ingin adaptif lagi.
- Label komposisi tidak lagi menampilkan persentase saat mode fixed.

## Catatan performa

Fixed resolution lebih berat. Pada Intel UHD dan demo 22-pass:

- 1280×720 fixed: sekitar **10–18 fps**.
- 1920×1080 fixed: sekitar **3 fps** (terlalu berat untuk GPU ini).

Kalau FPS terlalu rendah, pilihan yang masuk akal:

1. Turunkan resolusi komposisi ke **1280×720** dan biarkan fixed.
2. Nyalakan kembali **Adaptive render scale** (kualitas berubah-ubah).
3. Pilih **View → Visual Performance → Eco** dan kurangi layer/shader berat.

## Pengujian

- Unit test render scale: **5 PASSED**.
- Binary instalasi, `OPENVJ_RESOLUTION_TEST=1280x720` + `fixed_output=true`: log tidak
  memuat `render scale ...`; komposisi tetap 1280×720.
- Setting tetap tersimpan setelah restart.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
6282bf51c96bf0b3770c0bc8ea86bb1a3ee9eee4fd51883a5bc516b0db053c3e  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
