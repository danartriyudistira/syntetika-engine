# Syntetika Engine 1.0.3-pre.15 — Resync aman saat recording + suite lengkap (macOS arm64)

Pengujian berulang: **seluruh smoke test suite dijalankan 3× — semuanya PASSED, 0 FAIL**.
Satu edge case lagi ditemukan dan diperbaiki: **Resync saat take Session masih merekam**.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang diperbaiki di pre.15

- **Take yang sedang direkam tidak di-resync.** Slot recording (state 4/5) tidak lagi dianggap
  “playing”, jadi audio dan visual take tidak di-restart di tengah rekaman. Kalau hanya take
  itu yang aktif, status menyarankan menghentikan take dulu.
- Engine juga melewati slot recording sebagai pengaman tambahan, termasuk take multi-lane.

## Perbaikan yang sudah ada dari pre.14

- **Clip Toggle** di-resync tanpa menghentikan visualnya.
- **Resync dari Arrangement** tetap me-restart visual walau Session belum pernah dibuka.
- **Gain launch clip dipertahankan** (tidak kembali ke 100%).
- **Layer openVJ tidak bergeser** saat group dilipat; urutan mengikuti track engine.
- Track kosong maupun track terisi yang berhenti tidak ikut di-restart.

## Bukti pengujian

- Full suite 1: PASSED, 0 FAIL.
- Full suite 2 (dengan test audio Resync): PASSED, 0 FAIL.
- Full suite 3 (dengan guard recording): PASSED, 0 FAIL.
- `--session-resync` dijalankan 3× berturut-turut: PASSED semua.
- Test baru: clip audio di-launch pada velocity 50% lalu di-resync — posisi kembali 0 dan
  RMS tetap sama (`0.192 / 0.192`), membuktikan gain tidak berubah.
- `--live-record`, `--localization`, `--toolbar-overflow`, `--assistant`, `--release-notes`:
  PASSED.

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
4de07185c1b95eb7846abf2210648f8d623d6a8facc10574591b2f4c0d7e83a5  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
