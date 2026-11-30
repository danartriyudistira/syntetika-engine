# Analisis performa openVJ 1.0.3 (macOS Apple Silicon)

Tanggal: 30 Nov 2026. Host: macOS, Apple Silicon, 8 CPU, build Release.
Metode: `openvj-render` dirender langsung ke tekstur (tanpa window) selama 120 frame,
menunggu GPU selesai tiap frame; angka = waktu per frame pada 48 kHz/60 fps clock.
Skenario: 8 layer generator, masing-masing dengan satu clip, plus satu pass META
(`look`) dan preview monitor.

## Hasil render GPU

| Skenario | ms/frame | fps | CPU submit | GPU |
|---|---:|---:|---:|---:|
| 720p, 1 layer | 0.86 | 1157 | 0.09 ms | 0.74 ms |
| 720p, 8 layer | 3.11 | 322 | 0.48 ms | 2.26 ms |
| 720p, 8 layer + look | 3.95 | 253 | 0.70 ms | 2.95 ms |
| 720p, 8 layer + look + preview | 5.02 | 199 | 1.08 ms | 3.92 ms |
| 1080p, 8 layer | 6.94 | 144 | 1.52 ms | 4.65 ms |
| 1080p, 8 layer + look | 7.66 | 131 | 1.33 ms | 5.66 ms |
| 1080p, 8 layer + look + preview | 7.86 | 127 | 1.38 ms | 6.03 ms |
| **4K, 8 layer + look** | **23.83** | **42** | 2.52 ms | **20.75 ms** |
| **4K, 8 layer + look + preview** | **24.59** | **41** | 2.63 ms | **21.10 ms** |

Kesimpulan: GPU adalah biaya utama, bukan CPU submit. 1080p sangat sehat; **4K 8 layer
sudah di bawah 60 fps** sebelum adaptive scale. Setelah adaptive scale turun ke 75%
(2880×1620), biaya GPU turun sekitar 0.75² ≈ 56% → ~13–14 ms, cukup untuk 60 fps.

## Aplikasi nyata

Demo 720p dijalankan di depan (window visible, Terminal disembunyikan): **59 fps stabil**,
`passes` 3–15, tanpa drop berarti. Saat window tertutup/ter-occlude, macOS men-throttle
timer Slint ke **1.5 fps**; render GPU-nya sendiri hanya 1.8 ms. Jadi angka 1.5 fps itu
**bukan GPU**, melainkan App Nap/occlusion.

## Bug performa yang ditemukan & diperbaiki

### 1. Adaptive render scale tidak pernah aktif untuk beban GPU
`adapt_render_scale` hanya melihat waktu **CPU submit** dan baru turun bila >200 ms.
Pada 4K 8 layer, CPU submit 2.5 ms tetapi GPU 20.7 ms (42 fps), jadi skala tidak pernah
turun. Sekarang:
- `openvj-render` mengukur **GPU completion** lewat `Queue::on_submitted_work_done`.
- App menjumlahkan CPU submit + GPU completion.
- Ambang memakai budget FPS profil (1.25× frame budget), bukan 200 ms.
- Langkah turun 0.75 untuk overshoot ringan, 0.5 untuk overshoot berat; naik kembali
  1/0.75 dengan histeresis 2 detik.
- Sampel >100 ms (App Nap/occlusion) tidak dianggap beban GPU.
- Unit test baru: 4K 23.5 ms → 75%, overshoot berat → 50%, frame sehat → 100%,
  App Nap 250 ms → tidak berubah, mode 30 fps menerima interval 33 ms.

### 2. Thumbnail pause memakai asumsi 60 fps
`THUMB_FRAME_BUDGET` 22 ms dibandingkan dengan **CPU render time**, bukan interval frame.
Di mode 30 fps, interval 33 ms selalu dianggap over-budget; di GPU-bound, CPU cepat
sehingga thumbnail tetap jalan dan menambah beban. Sekarang budget memakai
`1.5 / FPS profil` dan interval frame sebenarnya (`frame_time`), dengan minimum 22 ms.

### 3. Test history basi
`cargo test -p openvj-app` gagal karena `VisualHistory::mark` sudah punya parameter
`composition: bool`, tetapi test lama belum diperbarui. Sudah diperbaiki; **57 test app
lulus**.

## Strategi optimasi berikutnya (berdasarkan pengukuran)

Prioritas tinggi:
1. **Kurangi bandwidth 4K.** Ada ~10 target HDR `Rgba16Float` full-size (clip A/B,
   layer mix, fx×3, group×2, comp×2). Di 4K satu target ≈63 MiB; total target dasar
   ≈0.7 GB sebelum overlay/router/mapping. Setiap pass membaca + menulis full-size.
   26 pass × ~133 MiB ≈ 3.5 GB per frame. Ini yang membatasi 4K.
   - Alias/pool target yang masa hidupnya tidak tumpang tindih.
   - Pakai `Rgba8Unorm` untuk rantai tanpa HDR/feedback; naikkan ke HDR hanya bila perlu.
   - Render effect internal di setengah resolusi saat beban tinggi.
   - Gabungkan pass yang berurutan (blend + look + opacity) menjadi satu shader.
2. **Aktifkan adaptive scale berbasis GPU** (sudah) dan pertimbangkan langkah 0.85
   lebih dulu agar kualitas tidak langsung turun ke 75%.
3. **App Nap untuk engine tersembunyi.** Jika output tidak terlihat tetapi masih ada
   Session still, timer Slint bisa 1.5 fps. Strategi: `NSProcessInfo` activity hanya
   selama still/outstanding job, atau pump still dari thread/loop terpisah.

Prioritas menengah:
4. **Cache bind group** per (pipeline, format, tekstur A, tekstur B). Saat ini
   `create_bind_group` dipanggil untuk setiap pass setiap frame. CPU submit 1–2.5 ms
   masih kecil, tetapi cache akan mengurangi churn.
5. **Hindari alokasi per frame**: `passes`, buffer uniform, `fx_data`, `HashSet` route.
6. **`keep_routes`** memindai semua layer untuk setiap live clip setiap frame meski
   tidak ada Router; cukup kumpulkan route saat loop layer berjalan.
7. **Preview**: di profil Quality preview dirender tiap frame pada resolusi penuh.
   Cap 30 fps atau target preview lebih kecil (mis. 960×540) menghemat ~5–10% GPU.

## Catatan

Angka bergantung GPU, resolusi, dan jumlah pass. Pengukuran ini bukan gate CI; gunakan
`cargo test -p openvj-render` untuk kebenaran render dan benchmark offscreen di atas
untuk regresi performa lokal.
