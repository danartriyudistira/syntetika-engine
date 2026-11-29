# Syntetika Engine 1.0.3-pre.7 — one arrangement per deck (macOS arm64)

Perubahan model: setiap deck sekarang punya **arrangement sendiri**, bukan potongan 32 bar dari
satu timeline. **1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer
Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**. Build
> 1.0.2 dan pre-release lama (v38) tidak dapat membukanya. Simpan salinan project sebelum
> mencoba.

## Yang berubah

- **Satu arrangement per deck** — clip deck aktif selalu mulai dari **bar 1**. Track,
  instrumen, device, dan mixer tetap sama untuk semua deck.
- **Tidak ada batas 32 bar** — audio panjang memutar durasi penuh selama deck-nya aktif.
- **Tidak ada tumpang tindih** — pindah deck memarkir arrangement deck lama dan memuat deck
  baru; hanya arrangement deck aktif yang berbunyi.
- **Deck baru benar-benar kosong** — 8 scene, arrangement kosong, lane section kosong.
- **Duplicate deck** menyalin clip dan section deck sumber; **Delete deck** menghapus
  arrangement deck itu.
- **Sections per deck**; nama otomatis “Section 1, 2, …” dihitung per deck.
- File v38 (pre.2–pre.6) dimigrasikan saat dibuka: region tiap deck dipindah menjadi
  arrangement deck itu, clip aktif ke bar 1, deck lain dimarkir.

## Batasan sementara

- Duplicate deck menyalin clip dan note; automation lane dan takes belum ikut.
- Move / Duplicate / Delete section **with content** masih dinonaktifkan saat project punya
  lebih dari satu deck.
- Clip Session tetap berbunyi saat pindah deck — itu perilaku live yang disengaja; gunakan
  Stop All untuk mematikan semuanya.
- Export/consolidate yang membaca seluruh timeline belum deck-aware.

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
c4bae65845a22a028c9e6511c3603f4016140162844f56ecc38ddc93fe41e31a  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
