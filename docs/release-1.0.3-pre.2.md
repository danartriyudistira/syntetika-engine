# Syntetika Engine 1.0.3-pre.2 — per-deck arrangements (macOS arm64)

Pre-release kedua **1.0.3**: setiap deck sekarang punya arrangement sendiri. **1.0.2 tetap
rilis stabil terbaru**. Build ini macOS Apple Silicon; installer Windows 1.0.3 menyusul.

> **Catatan format:** project yang disimpan dengan build ini memakai format **v37**; build
> 1.0.2 tidak dapat membukanya. Simpan salinan project sebelum mencoba.

## Yang baru

- **Satu arrangement per deck** — setiap deck memiliki rentang arrangement 32 bar pada satu
  timeline. Pindah deck menampilkan clip deck itu dari **bar lokal 1**, dan transport tetap
  berjalan.
- **Deck baru** mendapat 8 scene kosong dan rentang arrangement kosong.
- **Duplicate deck** menyalin clip deck sumber ke rentang deck baru; **Delete deck**
  menghapus clip di rentang deck itu.
- **Deck strip di Arrangement** — tab deck, `+ Deck`, klik kanan untuk Rename / Duplicate /
  Delete, dan catatan bahwa sections dipakai bersama.
- **Copy section to Session** — scene dikelompokkan per deck dengan nomor lokal Session;
  **New scene** masuk ke deck yang sedang dibuka.
- **Sections dan tempo tetap global**; hanya arrangement yang per deck.
- **Switch deck ditolak saat recording**, agar take menulis ke grid tempat ia mulai.

## Perbaikan

- Project format **v37** menyimpan rentang arrangement tiap deck. File v36 lama memakai
  aturan migrasi: lagu yang tersimpan menjadi milik **deck yang sedang terbuka**, deck lain
  mendapat rentang kosong setelahnya.
- File lama dengan clip melewati 32 bar tetap utuh: rentang deck aktif diperluas setelah
  semua clip dimuat.
- Switch deck tidak lagi me-rebuild seluruh Arrangement; clip deck lain disembunyikan dan
  viewport pindah ke bar lokal 1.
- Label **Sections** diberi ellipsis + tooltip saat kolom header sempit.

## Diketahui belum

- Duplicate deck menyalin clip dan note; **automation lane dan takes** belum ikut tersalin.
- Operasi range global (insert/delete time) masih bekerja pada timeline bersama; drag clip
  sudah dibatasi ke rentang deck aktif.
- Installer Windows 1.0.3 belum dibangun.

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
95acdf8b79d2fa6b600d4ee774024e45ed76c027642af47fc84855d219fde6e6  Syntetika-Engine-1.0.3-arm64.dmg
```

Windows x64 masih memakai installer stabil **1.0.2**.
