# Syntetika Engine 1.0.3-pre.4 — clip ownership per deck (macOS arm64)

Perbaikan untuk deck: clip sekarang milik **deck tempat clip itu dimulai**, jadi audio panjang
dari deck 1 tidak ikut muncul di deck 2. **1.0.2 tetap rilis stabil terbaru**. Build ini macOS
Apple Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai format **v38**; 1.0.2
> atau pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang diperbaiki

- **Kepemilikan clip berdasarkan titik mulai** — clip audio panjang yang mulai di deck 1 tidak
  lagi tampil di deck 2 hanya karena ekornya melewati bar 1 deck 2. Deck 2 tetap punya track
  yang sama, tetapi lane arrangement-nya kosong sampai ada clip yang benar-benar dimulai di
  deck itu.
- **Sections per deck** (dari pre.3): lane Sections hanya menampilkan section deck aktif; deck
  baru mulai dengan lane section kosong. Section lama dari file v37/pre.2 masuk ke deck
  pertama.
- **Drag clip audio di bar 1** tidak lagi terkunci saat clip mengisi penuh rentang deck; start
  clip tetap di dalam deck dan ekornya boleh melewati ujung rentang.
- Add, rename, delete marker, loop, select, dan Copy section to Session tetap per deck.

## Batasan sementara

- Move / Duplicate / Delete section **with content** dinonaktifkan saat project punya lebih
  dari satu deck, karena edit itu masih menggeser seluruh timeline.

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
8d6cd554e08523bddbfeca65698bc4a4245b1319c7cecf737220c39079dce524  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
