# Syntetika Engine 1.0.3-pre.20 — file project OpenVJ hanya lewat Nota saat hosted (macOS arm64)

Saat OpenVJ dijalankan dari Nota, tombol **New / Open / Save** dan **Find media** milik
OpenVJ sekarang **disembunyikan**. Project tetap dikelola dari menu **File** Nota, supaya
openVJ tidak menulis composition mentah yang bisa membuat project Nota tidak sinkron.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang berubah

- **Hosted OpenVJ**: tombol New/Open/Save dan Find media disembunyikan. Gunakan
  **File → New/Open/Save** di Nota.
- **Pengaman engine**: kalau perintah file standalone tetap terpanggil saat hosted, OpenVJ
  menolak dan menampilkan status bahwa project dikelola Nota. Ini mencegah file
  `visuals/composition.json` ditimpa format mentah.
- **Standalone OpenVJ**: tombol file tetap ada dan berfungsi seperti sebelumnya.
- Switch satu-window Nota ↔ OpenVJ, Play/Stop/Sync, dan auto-return tidak berubah.

## Pengujian

- `cargo test -p openvj-app`: **57 passed**.
- `cargo test -p openvj-render`: **43 passed** (2 ignored); `openvj-core`: **173 passed**.
- `--localization`, `--release-notes`, `--session-resync`: PASSED.
- Quit normal tetap menghapus marker recovery; dialog “didn’t shut down cleanly” tidak
  muncul setelah quit bersih.

## Instalasi macOS

1. Unduh `Syntetika-Engine-1.0.3-arm64.dmg`.
2. (Opsional) verifikasi:

   ```bash
   shasum -a 256 Syntetika-Engine-1.0.3-arm64.dmg
   ```

3. Buka image, seret **Syntetika Engine** ke **Applications**.
4. Build ini ad-hoc signed, belum notarized. Jika macOS menolak: klik kanan app →
   **Open** → **Open**, atau System Settings → Privacy & Security → **Open Anyway**.

Hanya Apple Silicon; belum ada build Intel.

## Checksums

```
e8063db45a769bece7cb57c1f75223f60b13e6b94927c7fee641b0b9bfd2327e  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
