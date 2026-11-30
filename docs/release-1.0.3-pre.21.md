# Syntetika Engine 1.0.3-pre.21 — Resync di samping Record (macOS arm64)

Tombol **Resync** dipindah dari samping Tap ke **transport console, tepat setelah Record**.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang berubah

- **Resync** sekarang ikon kecil di console **Stop / Play / Record / Resync**.
- Tooltip dan accessible name tetap “Resync”.
- Karena ikut console utama, tombol ini **tidak lagi ikut disembunyikan** oleh overflow
  toolbar sempit.
- Menu klik kanan slot/scene tetap punya **Resync playing clips**.
- Perilaku tidak berubah: hard restart semua clip Session yang sedang playing dari 0,
  audio + visual; take yang sedang direkam dilewati.

## Pengujian

- `--toolbar-overflow`: PASSED (part Resync dihapus dari daftar shed; key tetap di console).
- `--localization`, `--release-notes`: PASSED.
- `--session-resync`: PASSED.
- Build app dan bundle macOS: sukses.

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
839697fbd55296394b12deca54e974d5bf71478932edfde256dc630cd26cff2a  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
