# Syntetika Engine 1.0.3-pre.23 — shortcut Ctrl+Space untuk Resync (macOS arm64)

Tombol **Resync** sekarang punya shortcut **Ctrl+Space**, dan tooltip-nya menampilkan
shortcut itu (bukan lagi “Resolume-style”). **1.0.2 tetap rilis stabil terbaru.** Build ini
macOS Apple Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang berubah

- **Ctrl+Space** me-resync semua clip Session yang sedang playing, dari mana saja —
  termasuk saat window Nota tersembunyi di mode OpenVJ.
- Tooltip tombol Resync sekarang berbunyi **“Resync playing clips (Ctrl+Space)”**.
- Tombol tetap di console transport, di samping Record.
- Perilaku Resync tidak berubah: hard restart audio + visual dari 0; take rekaman dilewati.

> **Catatan macOS:** `Ctrl+Space` juga dipakai macOS untuk mengganti input source. Kalau
> sistem mengambil alih kombinasi ini lebih dulu, matikan shortcut input source tersebut di
> System Settings → Keyboard → Shortcuts → Input Sources, atau gunakan tombol Resync.

## Pengujian

- `--shortcuts`: PASSED (Ctrl+Space sengaja ditangani di jalur key global, bukan sebagai
  default katalog yang bisa diedit, karena macOS me-reserve chord ini).
- `--localization`, `--release-notes`, `--session-resync`: PASSED.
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
4aa4192141af0c9786fcd1d8e4470425d93efc7d7ee3fb1b4da3687da13cee89  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
