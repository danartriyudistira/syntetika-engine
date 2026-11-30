# Syntetika Engine 1.0.3-pre.17 — performa openVJ: adaptive scale berbasis GPU (macOS arm64)

Analisis performa openVJ menemukan dua bug penting dan keduanya diperbaiki: **adaptive
render scale tidak pernah bereaksi terhadap beban GPU**, dan **thumbnail pause memakai
asumsi 60 fps**. **1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon;
installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Hasil pengukuran openVJ (satu core/GPU, offline)

| Skenario | ms/frame | fps |
|---|---:|---:|
| 720p, 8 layer + look + preview | 4.9 | 205 |
| 1080p, 8 layer + look | 7.8 | 129 |
| 1080p, 8 layer + look + preview | 8.1 | 124 |
| **4K, 8 layer + look** | **23.8** | **42** |
| **4K, 8 layer + look + preview** | **24.1** | **42** |

Demo 720p dengan window terlihat: **59 fps stabil**. Aplikasi yang tertutup/ter-occlude
turun ke ~1.5 fps karena timer macOS di-throttle (App Nap/occlusion), bukan GPU — render
GPU-nya hanya ~1.8 ms. Detail: [`docs/perf-openvj-1.0.3.md`](../docs/perf-openvj-1.0.3.md).

## Yang diperbaiki

- **Adaptive render scale sekarang melihat GPU.** `openvj-render` mengukur GPU completion
  lewat `Queue::on_submitted_work_done`; app menjumlahkan CPU submit + GPU. Ambang memakai
  budget FPS profil, bukan 200 ms. 4K 8 layer turun ke **75% (≈60 fps)** alih-alih tetap
  42 fps; langkah 0.75 menjaga kualitas, 0.5 hanya untuk overshoot berat.
- **Thumbnail pause memakai interval frame nyata** dan budget sesuai profil. Mode 30 fps
  tidak lagi selalu dianggap over-budget karena frame 33 ms.
- **Test `VisualHistory` yang basi** (parameter `composition`) diperbaiki.

## Test

- `cargo test -p openvj-core`: **173 passed**.
- `cargo test -p openvj-render`: **43 passed** (2 ignored).
- `cargo test -p openvj-app`: **57 passed**.
- `--release-notes`, `--localization`: PASSED.
- Benchmark offscreen baru: `cargo run --release -p openvj-render --example bench`.

## Strategi optimasi berikutnya

Prioritas utama adalah **bandwidth 4K**: ~10 target HDR `Rgba16Float` full-size (≈0.7 GB
di 4K) dan ~26 pass full-screen per frame. Kandidat: alias/pool target, `Rgba8` untuk
rantai tanpa HDR, effect internal setengah resolusi, dan menggabungkan pass berurutan.
Berikutnya: cache bind group, kurangi alokasi per frame, dan `keep_routes` yang masih
memindai semua layer tiap frame.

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
d45e6fcd721ad4cbc06eecac9d3a896a5b911c525f47e4a4e81548d89094e62d  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
