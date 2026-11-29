# Syntetika Engine 1.0.3-pre.13 — Resync beside Tap, restarts what is playing (macOS arm64)

Tombol **Resync** sekarang ada di **transport bar, tepat di samping Tap (tempo)**, dan bekerja
pada **clip yang sedang playing** — bukan pada seleksi. **1.0.2 tetap rilis stabil terbaru.**
Build ini macOS Apple Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang berubah

- **Tombol Resync pindah ke samping Tap** di transport bar, jadi bisa dipakai dari Arrangement
  maupun Session.
- **Resync me-restart semua clip Session yang sedang playing** ke posisi 0, bersama-sama,
  seperti Resync di Resolume — tanpa menunggu bar/quantum berikutnya.
- **Seleksi tidak berubah**; clip yang tidak playing tidak ikut di-restart.
- Slot kosong dan track yang berhenti dilewati; tidak ada track lain yang dihentikan.
- Visual slot ikut di-reset saat clip-nya di-resync.
- Menu klik kanan slot/scene tetap punya **Resync playing clips**.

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
fbff25097504337a1184dac1d46083d4637b21da0712ed2abccb7accdda3ca8a  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
