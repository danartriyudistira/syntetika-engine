# Syntetika Engine 1.0.3-pre.3 — sections per deck (macOS arm64)

Pre-release ketiga **1.0.3**: sections sekarang milik deck masing-masing, plus perbaikan drag
clip audio di awal timeline. **1.0.2 tetap rilis stabil terbaru**. Build ini macOS Apple
Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai format **v38**; build
> 1.0.2 (atau pre-release sebelumnya) tidak dapat membukanya. Simpan salinan project sebelum
> mencoba.

## Yang berubah

- **Sections per deck** — lane Sections hanya menampilkan section deck yang sedang terbuka.
  Deck baru mulai dengan **lane section kosong**, jadi bisa langsung membuat section sendiri.
  Section lama dari file v37/pre.2 dipindahkan ke deck yang sedang terbuka saat file disimpan.
- **Nama otomatis per deck** — “Section 1, 2, …” menghitung urutan di dalam deck itu.
- **Hapus semua sections** hanya menghapus section deck aktif.
- **Drag clip audio di bar 1** — clip yang mengisi penuh rentang deck tidak lagi terkunci di
  awal. Start clip tetap di dalam deck; ekornya boleh melewati ujung rentang.
- **Section “dengan content”** (move / duplicate / delete with content) dinonaktifkan saat
  project punya lebih dari satu deck, karena edit itu masih menggeser seluruh timeline. Add,
  rename, delete marker, loop, select, dan Copy section to Session tetap per deck.
- Project format **v38** menyimpan deck pemilik tiap section.

## Yang sudah ada dari pre.2

- Satu arrangement span 32 bar per deck, bar lokal 1, transport lanjut saat pindah deck.
- Deck baru: 8 scene + arrangement kosong; Duplicate menyalin clip; Delete menghapus clip.
- Deck strip + menu Rename / Duplicate / Delete.
- Switch, add, dan duplicate deck ditolak saat recording.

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
b654c75c253540690e3029292a88fb0f73430f9c0e9876f0f0a7e72e6c0fb13b  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
