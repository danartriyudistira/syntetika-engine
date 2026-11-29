# Syntetika Engine 1.0.3-pre.12 — Resolume-style hard resync (macOS arm64)

Resync sekarang bekerja seperti **Resync di Resolume Arena**: semua clip yang dipilih
**langsung melompat ke posisi 0** dan mulai bersama, tanpa menunggu bar/quantum berikutnya.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Perilaku Resync

- **Hard restart**, bukan menunggu quantum. Semua clip terisi dalam seleksi di-reset ke
  posisi 0 pada **blok audio berikutnya** dan mulai bersamaan.
- Cakupan:
  - satu **slot**,
  - satu **group** (semua clip group),
  - satu **scene** (semua clip terisi di baris itu, masing-masing dari 0).
- Scene selection **tidak** melakukan scene launch: track kosong tidak dihentikan, seleksi
  tidak berpindah.
- Slot kosong dilewati; track lain tidak berhenti.
- Visual slot ikut di-reset segera.
- Menu klik kanan slot/scene me-resync clip/baris yang diklik.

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
37cd38df77aa95417f6a49f2b0c013037a4299473b62cb26991a962bbd236126  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
