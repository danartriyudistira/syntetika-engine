# Syntetika Engine 1.0.3-pre.10 — resync is a clip action (macOS arm64)

Perbaikan Resync: **tidak lagi men-trigger scene** dan tidak memindahkan clip ke scene 1.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang diperbaiki

- **Resync hanya untuk clip/group.** Resync bukan scene launch: jika yang terpilih adalah
  scene, Resync menolak dan meminta memilih clip/group.
- **Menu klik kanan slot** me-resync clip yang diklik, bukan scene yang sedang terpilih.
- **Seleksi tidak berubah** setelah resync; clip tetap terpilih.
- **Deck mengikuti clip**: kalau clip berasal dari deck lain, deck itu dibuka agar clip
  tetap valid — bukan pindah ke scene 1.
- Slot kosong dilewati; track lain tidak berhenti.
- Visual slot tetap di-trigger ulang.

## Yang sudah ada

- Session resync (pre.8), satu arrangement per deck (pre.7), sections per deck, audio
  panjang full, tanpa tumpang tindih antar-deck.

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
86e02a06be04002ad95d0311d131a4a4310854c7ff1943f1f3e7c75b3f23e733  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
