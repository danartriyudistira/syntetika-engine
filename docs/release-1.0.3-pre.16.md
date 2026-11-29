# Syntetika Engine 1.0.3-pre.16 — analisis performa + optimasi Resync (macOS arm64)

Analisis performa lengkap untuk 1.0.3 sudah dijalankan. Hasil utama: **tidak ada regresi
steady-state** dari fitur Resync, engine idle 0%, dan 32 track playing masih ~15× real-time.
Satu optimasi kecil diterapkan: Resync tidak lagi me-repaint grid Session yang tersembunyi.
**1.0.2 tetap rilis stabil terbaru.** Build ini macOS Apple Silicon; installer Windows 1.0.3
menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai **format v39**; 1.0.2
> dan pre-release lama tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Ringkasan performa (satu core)

| Skenario | ms per detik audio | RTF |
|---|---:|---:|
| Nota Chamber ×8 pada Synth | 274.04 | 3.6× |
| Twin, chord 12 voice | 147.34 | 6.8× |
| Twin Layer 6 + 6 | 138.72 | 7.2× |
| Pentad, chord 16 voice | 65.69 | 15.2× |
| **32 track, semua playing** | **64.97** | **15.4×** |
| **16 track, semua playing** | **32.03** | **31.2×** |
| 32 track kosong | 12.77 | 78.3× |
| Synth satu track | 1.98 | 506× |

- Render pool: 156 track overload buffer 64 frame → **0 dari 4125 blok terlambat**.
- Bounce 16 track: **113 ms paralel vs 388 ms** satu thread.
- Idle engine: **0.0% core** (thread parkir); aplikasi idle ~1.1% core, ~120 MB RSS.
- Resync 64 track: queue engine **0.23 µs**, scan UI **12.4 µs**, spike blok audio
  **+47 µs** — jauh di bawah anggaran blok, bahkan buffer 64 frame.

Detail metode dan tabel lengkap: [`docs/perf-1.0.3.md`](../docs/perf-1.0.3.md).

## Yang dioptimalkan

- **Resync dari view lain tidak me-repaint grid Session yang tersembunyi.** Grid tetap
  di-refresh oleh UI clock saat terlihat.
- **Pemetaan layer openVJ tanpa alokasi per panggilan.** Daftar track engine dipakai ulang
  untuk `VisualLayer` dan `TrackForVisualLayer`.

## Catatan pengujian

- Full smoke suite dijalankan **3×: PASSED semua, 0 FAIL**.
- `--session-resync` 3× berturut-turut: PASSED.
- `--perf` dan `--cpu`: PASSED saat dijalankan sendiri. Jangan menjalankan keduanya
  bersamaan — test late-block overload sensitif terhadap beban CPU lain.
- `--live-record`, `--localization`, `--toolbar-overflow`, `--release-notes`: PASSED.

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
0229cf0546b146c6fb417c8d9f876e747443d8c169d0f4336f09c2094cfc22df  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
