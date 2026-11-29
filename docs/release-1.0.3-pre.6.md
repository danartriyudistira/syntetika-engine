# Syntetika Engine 1.0.3-pre.6 — deck-scoped playback (macOS arm64)

Perbaikan utama: **hanya arrangement deck yang sedang terbuka yang berbunyi**. Audio dari deck
sebelumnya berhenti saat pindah deck, termasuk ekor clip yang panjang. **1.0.2 tetap rilis
stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai format **v38**; 1.0.2
> atau pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang diperbaiki

- **Playback per deck** — clip arrangement milik deck lain tidak lagi ikut berbunyi. Suara
  deck 1 dan deck 2 tidak menumpuk.
- **Audio panjang tidak terpotong** — clip audio memutar durasi penuh selama deck-nya aktif,
  walaupun melewati batas 32 bar deck. Pindah deck menghentikan suara deck lama, bukan
  memotong lagu di tengah.
- **Catatan MIDI deck lama dilepas** saat pindah deck, jadi tidak ada note yang menggantung.
- Semua perbaikan sebelumnya tetap ada:
  - section milik deck masing-masing; deck baru tanpa lane section kosong,
  - clip milik deck tempat ia dimulai,
  - drag/trim audio di bar 1,
  - duplicate deck menyalin clip, delete menghapus clip deck itu.

## Catatan perilaku

- **Clip Session tetap berbunyi** saat pindah deck — itu perilaku live yang disengaja. Yang
  di-scope per deck adalah **clip Arrangement**. Gunakan Stop All jika ingin semuanya diam.
- Move / Duplicate / Delete section **with content** masih dinonaktifkan saat project punya
  lebih dari satu deck.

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
0b01c7a355bc8b8d622f6eae27cd2e5573f0e22a40c4fca19551d00111011fde  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
