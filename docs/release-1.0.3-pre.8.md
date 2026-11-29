# Syntetika Engine 1.0.3-pre.8 — Session resync (macOS arm64)

Menambahkan tombol **Resync** di Session untuk menyelaraskan ulang klip yang dipilih.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang baru

- **Tombol Resync** di toolbar Session. Klik untuk men-trigger ulang klip yang dipilih
  bersamaan pada **launch quantum berikutnya**, sehingga loop-nya kembali sejajar.
- **Menu klik kanan slot dan scene** juga punya **Resync**.
- Cakupan seleksi:
  - satu slot,
  - satu group (semua track di dalamnya),
  - satu scene (semua slot terisi di baris itu).
- Slot kosong dilewati; track lain tidak ikut berhenti.
- Visual slot ikut di-trigger ulang.

## Yang sudah ada dari pre.7

- Satu arrangement per deck, selalu mulai bar 1; track/mixer shared.
- Audio panjang full; pindah deck tidak menumpuk suara.
- Sections per deck; deck baru tanpa lane section kosong.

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
0b88d04052af277c0e72b91149b7e4eaefd5c2d291db178c03192243a0a67b15  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
