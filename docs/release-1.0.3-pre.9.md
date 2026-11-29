# Syntetika Engine 1.0.3-pre.9 — resync keeps the selected clip (macOS arm64)

Perbaikan Resync: memilih clip di deck lain tidak lagi memindahkan seleksi ke scene 1.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang diperbaiki

- **Resync tetap di clip yang dipilih.** Jika clip berada di deck lain, deck itu dibuka dan
  clip tetap terpilih; seleksi tidak melompat ke scene 1.
- **Resync** tetap men-trigger slot/group/scene bersama pada launch quantum berikutnya.
- Slot kosong dilewati; track lain tidak berhenti.
- Visual slot ikut di-trigger ulang.

## Yang sudah ada dari pre.8

- Tombol Resync di toolbar Session dan menu klik kanan slot/scene.
- Satu arrangement per deck (pre.7), sections per deck, audio panjang full, tanpa tumpang
  tindih antar-deck.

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
36dc4d4e1f8037c085cd21e74aa41a23b2f2960c584c47755c582d8c86c4fe6e  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
