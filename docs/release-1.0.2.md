# Syntetika Engine 1.0.2 — pre-release · layer & composition panels (macOS arm64)

Rilis ini ditandai **Pre-release** di GitHub. Panel **Layer** dan **Composition** serta ikon
baru tersedia untuk uji coba macOS arm64; **1.0.1 tetap rilis stabil terbaru**. Installer
Windows x64 menyusul setelah build di PC Windows.

## Yang baru

- **Ikon Syntetika baru** — huruf **S** geometris tegas, hijau sinyal `#8CFF32` di atas hitam
  `#050705`, menggantikan ikon script oranye. Asset macOS `.icns`, Windows `.ico` dan Linux PNG
  berasal dari satu sumber `src/nota/assets/syntetika-icon.svg`.
- **Layer panel** — klik header track di Session; tab OpenVJ menampilkan layer track itu:
  **Opacity, Transition, Blend, Bypass** dan rantai efek layer. Efek bisa ditambah, dihapus,
  diurutkan, di-bypass, diatur mix dan parameternya.
- **Composition panel** — pilih **Master**; tab OpenVJ menampilkan **Visual master**,
  **Crossfader**, **Curve** dan rantai efek composition.
- Klik slot biasa tetap membuka panel **Clip**.
- Edit Layer/Composition masuk ke undo/redo dan tersimpan di `visuals/composition.json`.

## Perbaikan

- Versi aplikasi (splash, status bar, What's New) memakai versi produk **1.0.2**, terpisah dari
  versi engine Nota.
- Semua perubahan 1.0.1 tetap ada: Session clip length, openVJ stills, perbaikan playback,
  splash dan branding Syntetika.

## Instalasi macOS

1. Unduh `Syntetika-Engine-1.0.2-arm64.dmg`.
2. (Opsional) verifikasi:

   ```bash
   shasum -a 256 Syntetika-Engine-1.0.2-arm64.dmg
   ```

3. Buka image, seret **Syntetika Engine** ke **Applications**.
4. Build ini ad-hoc signed, belum notarized. Jika macOS menolak: klik kanan app →
   **Open** → **Open**, atau System Settings → Privacy & Security → **Open Anyway**.

Hanya Apple Silicon; belum ada build Intel.

## Checksums

```
5bd02a6cf4156793d43fd24779513c7de15adbcc6e2cf9c03ba217c63f14c3c4  Syntetika-Engine-1.0.2-arm64.dmg
```

Windows x64 masih memakai installer 1.0.1 sampai build Windows berikutnya.
