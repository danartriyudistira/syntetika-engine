# Syntetika Engine 1.0.3-pre.19 — switch OpenVJ lebih tahan cold start (macOS arm64)

Perbaikan lanjutan untuk switch satu-window Nota ↔ OpenVJ, plus pembersihan dialog
**“Nota didn’t shut down cleanly”** yang tertinggal dari pengujian force-quit.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang diperbaiki

- **Dialog recovery tidak muncul lagi setelah quit normal.** Marker sesi dibersihkan saat
  aplikasi ditutup; snapshot lama dari pengujian force-quit sudah dihapus. Fitur recovery
  tetap ada untuk crash sungguhan.
- **Switch menunggu cold start lebih lama**: 6 detik sebelum menyatakan gagal. Kalau engine
  baru siap setelah beberapa detik, Nota tidak lagi berakhir dengan dua window.
- **Tombol Tap dan BPM ± OpenVJ tidak aktif saat hosted.** Nota tetap satu-satunya master
  tempo; tap/nudge lokal tidak bisa menggeser clock visual.
- **Auto-return** tetap: OpenVJ ditutup/crash → Nota kembali; helper restart dalam keadaan
  hidden (tidak membuka dua window).
- **Mode multi-window lama tetap**: View → OpenVJ masih membuka window OpenVJ terpisah.

## Pengujian

- Switch Nota → OpenVJ dan kembali lewat tombol **◀ NOTA**.
- Play/Stop/Sync dari OpenVJ diterima Nota.
- Simulasi crash helper saat Nota hidden: Nota kembali otomatis, helper restart hidden.
- **Quit normal**: `recovery/session.active` hilang; launch berikutnya tidak menampilkan
  dialog recovery.
- `--localization`, `--release-notes`, `--session-resync`: PASSED.
- `cargo test -p openvj-app`: 57 passed; `openvj-render`: 43 passed; `openvj-core`: 173 passed.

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
3952dcdc30df6f171247c8077436095a90b1c8bf4b811199610870c57fe3a417  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
