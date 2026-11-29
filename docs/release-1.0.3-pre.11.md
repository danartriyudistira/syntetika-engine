# Syntetika Engine 1.0.3-pre.11 — resync every selected clip from 0 (macOS arm64)

Perbaikan Resync: semua clip dalam seleksi di-trigger ulang **bersamaan dari posisi 0**,
tanpa meluncurkan scene dan tanpa memindahkan seleksi. **1.0.2 tetap rilis stabil terbaru.**
Build ini macOS Apple Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Perilaku Resync

- **Slot**: clip itu mulai lagi dari 0.
- **Group**: semua clip di group itu mulai lagi dari 0, bersama.
- **Scene**: setiap clip terisi di baris itu di-trigger ulang **satu per satu dari 0** — ini
  bukan scene launch, jadi track kosong tidak dihentikan dan seleksi tidak berpindah.
- Semua clip yang di-resync berangkat pada **launch quantum berikutnya**, sehingga beat-nya
  presisi dan sejajar.
- Slot kosong dilewati; track lain tidak berhenti.
- Visual slot ikut di-trigger ulang.
- Menu klik kanan pada slot/scene me-resync clip/baris yang diklik.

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
ad4aeebd537128eb74078b3969584ca07051174ecdc6bf2a83631193a4db2da2  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
