# Syntetika Engine 1.0.2 — pre-release · layer, composition & section-to-Session (macOS arm64)

Rilis ini ditandai **Pre-release** di GitHub. Panel **Layer** dan **Composition**, ikon baru,
serta **Copy section to Session** tersedia untuk uji coba macOS arm64; **1.0.1 tetap rilis
stabil terbaru**. Installer Windows x64 menyusul setelah build di PC Windows.

## Yang baru

- **Ikon Syntetika baru** — huruf **S** geometris tegas, hijau sinyal `#8CFF32` di atas hitam
  `#050705`, menggantikan ikon script oranye. Asset macOS `.icns`, Windows `.ico` dan Linux PNG
  berasal dari satu sumber `src/nota/assets/syntetika-icon.svg`.
- **Layer panel** — klik header track di Session; tab OpenVJ menampilkan layer track itu:
  **Opacity, Transition, Blend, Bypass** dan rantai efek layer. Efek bisa ditambah, dihapus,
  diurutkan, di-bypass, diatur mix dan parameternya.
- **Composition panel** — pilih **Master**; tab OpenVJ menampilkan **Visual master**,
  **Crossfader**, **Curve** dan rantai efek composition.
- **Copy section to Session** — klik kanan section di lane Sections, pilih **Copy section to
  Session**, lalu scene tujuan atau **New scene**. Semua clip dalam rentang section masuk ke
  satu scene, dipotong di batas section dan loop tepat sepanjang section. Beberapa clip MIDI
  di satu track digabung; clip audio mempertahankan offset-nya. Satu langkah undo.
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
b2ba322b7065c73937253dbf5a3ad4fb8ef7daebf5da6f7a1a1a559c17667736  Syntetika-Engine-1.0.2-arm64.dmg
```

Windows x64 masih memakai installer 1.0.1 sampai build Windows berikutnya.
