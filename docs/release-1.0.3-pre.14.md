# Syntetika Engine 1.0.3-pre.14 — Resync: perbaikan visual, gain, dan layer (macOS arm64)

Analisis fitur **Resync playing** menemukan beberapa bug dan semuanya diperbaiki.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Bug yang diperbaiki

- **Clip Toggle tidak lagi berhenti saat di-resync.** Sebelumnya audio clip Toggle di-restart,
  tetapi visual-nya justru dihentikan karena dianggap klik toggle. Sekarang visual ikut
  di-restart.
- **Resync dari Arrangement sekarang ikut me-restart visual.** Sebelumnya, kalau Session
  belum pernah dibuka, peta layer belum terbentuk sehingga visual tidak di-reset.
- **Gain clip tidak berubah.** Resync tidak lagi mengembalikan volume launch ke 100%; gain
  clip yang sedang playing dipertahankan.
- **Layer openVJ tidak bergeser saat group dilipat.** Urutan layer sekarang mengikuti urutan
  track engine (sama dengan layout openVJ), bukan kolom Session yang menyembunyikan anak group.
- **Track berisi yang sedang berhenti tidak ikut di-restart.** Resync hanya menyentuh clip yang
  benar-benar playing; track kosong maupun track terisi yang berhenti dilewati.
- Tombol Resync tetap di **samping Tap** di transport bar; menu klik kanan slot/scene juga
  tersedia.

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
509d8849e98fe7815794f5619edca5c630937531f6cf43e5c29c48c3db764081  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
