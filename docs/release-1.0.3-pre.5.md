# Syntetika Engine 1.0.3-pre.5 — no empty section lane (macOS arm64)

Perbaikan UI: deck tanpa section tidak lagi menampilkan lane Sections kosong.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai format **v38**; 1.0.2
> atau pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang berubah

- **Lane Sections hanya muncul jika deck aktif punya section.** Deck baru tidak lagi
  menampilkan baris kosong.
- **Menambah section pertama**:
  - klik kanan **ruler** → **Add section here** (pada beat yang diklik), atau
  - klik kanan area kosong Arrangement → **Add section at playhead**.
  Setelah section pertama dibuat, lane Sections langsung muncul.
- Toggle **View → Toggle sections** tetap menghormati preferensi; pada deck kosong status
  bar menjelaskan bahwa deck belum punya section.
- Semua perbaikan pre.4 tetap ada: clip milik deck tempat ia dimulai (audio panjang tidak
  muncul di deck berikutnya), sections per deck, dan drag clip audio di bar 1.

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
c532dba8b81715c1b2b9d5ae36b7fd19d67817c88f1d716475d523fb3e6b5cc7  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
