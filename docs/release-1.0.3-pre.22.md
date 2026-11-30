# Syntetika Engine 1.0.3-pre.22 — Play di Session melanjutkan clip Session (macOS arm64)

Bug diperbaiki: setelah **Stop** di Session view, menekan **Space** memutar timeline
Arrangement, bukan clip Session yang tadi berbunyi. Sekarang Space/Play di Session view
**melanjutkan performance Session terakhir**. **1.0.2 tetap rilis stabil terbaru.** Build ini
macOS Apple Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang diperbaiki

- Sebelum transport global berhenti, Nota **mencatat slot Session yang sedang playing**.
- Saat Space / Play / Shift+Space ditekan lagi **di Session view** dan transport berhenti,
  slot tersebut **diluncurkan kembali** (audio + visual), bukan Arrangement.
- **Back to Arrangement** dan **Stop All** menghapus catatan itu, jadi Play berikutnya
  kembali ke perilaku normal.
- Di **Arrangement view**, Space/Play tetap memutar timeline seperti sebelumnya.
- Snapshot juga dibersihkan saat pindah deck, supaya tidak melanjutkan clip dari deck lama.

## Pengujian

- Test baru: `Session PlayStop asks to resume the last clips, not the Arrangement` — PASS.
- Test baru: `a global stop snapshots the Session performance before clearing it` — PASS.
- `--session-resync`, `--localization`, `--release-notes`: PASSED.
- Build app + bundle macOS: sukses.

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
b1fe367571982ed177f7a245540e39ddd146224f8ff925c476f2d45eee918af6  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
