# Syntetika Engine 1.0.3-pre.18 — switch Nota ↔ OpenVJ dalam satu window kerja (macOS arm64)

Sekarang ada tombol **OpenVJ** di Nota dan tombol **Nota** di OpenVJ. Saat switch, Nota
disembunyikan dan editor OpenVJ tampil mengikuti posisi/ukuran window Nota; saat kembali,
Nota muncul lagi. **1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon;
installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang baru

- **Tombol OpenVJ di Nota**, di samping tombol Arrangement/Session/Modular.
- **Tombol Nota di OpenVJ** untuk kembali. Hanya tombol, tanpa shortcut baru.
- **OpenVJ mengikuti bounds window Nota** (posisi, ukuran, maximized; fullscreen Nota
  dikembalikan setelah switch).
- **Play/Pause dan Stop dari OpenVJ** mengontrol transport Nota; Nota tetap master clock.
- **Sync (A/V)** dari OpenVJ me-restart semua clip Session yang playing dari 0 — audio dan
  visual bersama — lalu menyelaraskan clock visual ke clock Nota.
- Selama hosted, tombol BPM ± dan TAP lokal OpenVJ dinonaktifkan agar tidak ada dua master
  tempo.
- **Mode lama tetap utuh**: View → OpenVJ masih membuka window OpenVJ terpisah seperti
  sebelumnya.
- **Auto-return**: kalau OpenVJ ditutup, crash, atau bridge putus saat Nota hidden, Nota
  muncul kembali otomatis. Kalau restart engine terlambat, popup OpenVJ yang tertunda
  dibatalkan.

## Pengujian

- Switch Nota → OpenVJ: OpenVJ tampil dengan bounds `0,30 1920×972` dan Nota tersembunyi.
- Switch balik lewat tombol Nota: OpenVJ hidden, Nota kembali.
- `notaTransport` dan `notaResync` diterima Nota dari OpenVJ (Play/Stop/Sync).
- Simulasi crash helper saat Nota hidden: Nota kembali otomatis, helper restart dalam
  keadaan hidden (tidak membuka dua window).
- `--localization`, `--release-notes`, `--session-resync`: PASSED.
- `cargo test -p openvj-app`: **57 passed**; `openvj-render`: **43 passed** (2 ignored);
  `openvj-core`: **173 passed**.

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
4e25f4db5a153cc185cb282ed596776b4275f7fd0f2e0ad821051f320799f235  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
