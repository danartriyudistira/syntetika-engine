# Analisis performa 1.0.3 (macOS Apple Silicon)

Tanggal: 30 Nov 2026. Host: macOS, Apple Silicon, 8 CPU, AppleClang 14, build Release.
Metode: `tests/perf/nota_perf` (offline render 48 kHz, blok 512 frame), 3 putaran per
skenario, diambil waktu tercepat. Angka = **ms CPU per 1 detik audio**; makin kecil makin
baik. RTF = berapa kali real-time yang masih bisa dirender satu core.

## Mesin render

| Skenario | ms/detik | RTF |
|---|---:|---:|
| Nota Chamber ×8 pada Synth | 274.04 | 3.6× |
| Twin, chord 12 voice + filter/FX | 147.34 | 6.8× |
| Nota Auto Shift ×8 | 147.13 | 6.8× |
| Twin Layer, 6 + 6 voice | 138.72 | 7.2× |
| Nota Vocoder ×8 | 67.34 | 14.9× |
| Pentad, chord 16 voice | 65.69 | 15.2× |
| **32 track, semua playing** | **64.97** | **15.4×** |
| Nota Reverb ×8 | 63.37 | 15.8× |
| Twin, satu track | 34.64 | 28.9× |
| **16 track, semua playing** | **32.03** | **31.2×** |
| 32 track, 1 dari 4 playing | 28.14 | 35.5× |
| 32 track kosong | 12.77 | 78.3× |
| Synth satu track | 1.98 | 506× |
| Drum Rack, 4 pad | 1.06 | 945× |

Catatan: angka di atas satu core. Mesin audio memakai buffer 64–512 frame; untuk buffer
64 frame, satu blok hanya 1.33 ms, jadi skenario terberat (Chamber ×8) memakai sekitar
20% anggaran blok rata-rata. Masih ada headroom, tetapi efek berat berlapis adalah yang
pertama mendekati batas.

## Render pool (paralel)

- 16 track real-time: render thread tetap parkir (0.0% core); total 28.1% core.
- Overload 156 track, buffer 64 frame: 0 dari 4125 blok terlambat setelah warm-up.
- Bounce 16 track: 113 ms paralel vs 388 ms satu thread (3.4× lebih cepat).
- Export 8192-frame: 294 ms vs 839 ms (2.85× lebih cepat).
- Idle engine: 0.0% core selama 5 detik (thread parkir, tidak spinning).
- Aplikasi terpasang saat idle: ~1.1% satu core, ~120 MB RSS.

## Resync

Microbenchmark 64 track yang semuanya playing:

| Operasi | Waktu |
|---|---:|
| Queue resync semua track (engine) | 0.23 µs untuk 64 track (~3.6 ns/track) |
| Scan UI (`TryGetTrackInfo` + playing + state) | 12.4 µs (~194 ns/track) |
| Blok audio yang menerapkan resync | 0.196 ms vs 0.149 ms normal (**+47 µs**) |

Kesimpulan: biaya Resync didominasi scan/repaint UI, bukan engine. Spike audio +47 µs
untuk 64 clip masih jauh di bawah anggaran blok, bahkan buffer 64 frame. Saat Session
tidak terlihat, repaint grid sekarang dilewati.

Perubahan 1.0.3 juga menghapus alokasi `List` per panggilan pemetaan layer openVJ
(`VisualLayer`/`TrackForVisualLayer`); pemetaan kini memakai daftar track engine yang
dipakai ulang.

## Catatan metodologi

Test performa sensitif terhadap beban mesin. Saat `--perf` dijalankan bersamaan dengan
test CPU yang membakar satu core, dua cek late-block overload gagal; saat dijalankan
sendiri hasilnya **PASS, 0 dari 4125 blok terlambat**. Jalankan gate performa tanpa
pekerjaan berat lain.
