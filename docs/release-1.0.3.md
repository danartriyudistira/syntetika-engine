# Syntetika Engine 1.0.3-pre.1 — deck clarity (macOS arm64)

Pre-release pertama **1.0.3**: kejelasan deck di Arrangement. **1.0.2 tetap rilis stabil
terbaru**. Build ini macOS Apple Silicon; installer Windows 1.0.3 menyusul setelah build di
PC Windows.

## Yang baru

- **Deck strip di Arrangement** — tab deck, tombol **+ Deck**, dan catatan bahwa arrangement
  serta sections masih dipakai bersama semua deck.
- **Menu tab deck** — klik kanan deck di Arrangement untuk **Rename / Duplicate / Delete**
  tanpa pindah ke Session.
- **New Deck** membuka **8 scene kosong**, bukan satu baris.
- **Copy section to Session** — scene dikelompokkan per deck dengan nomor lokal Session;
  **New scene** masuk ke deck yang sedang dibuka.
- **Sections · shared** — label lane menegaskan sections milik project, bukan per deck.
- **Switch deck ditolak saat recording**, agar take selalu menulis ke grid tempat ia mulai.

## Perbaikan

- Switch deck tidak lagi me-rebuild seluruh Arrangement; hanya strip deck yang di-refresh.
- Label **Sections** diberi ellipsis + tooltip saat kolom header sempit.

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
136979a41ebb85fea61c3a21dd54db9c2723b2115cddc9ff7ebee56e63e7c0a8  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
