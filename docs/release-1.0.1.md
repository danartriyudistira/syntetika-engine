# Syntetika Engine 1.0.1 — visual engine on demand (Windows x64 + macOS arm64)

Rilis patch untuk **Windows x64** dan **macOS arm64** — keduanya dari sumber yang sama.
Semua versi **0.1.x** tetap beta / pre-release.

> Build ini **menggantikan installer 1.0.1 sebelumnya**: asset di-clobber dan hash di bawah
> adalah yang terbaru. Nomor versi tetap 1.0.1.

## Yang berubah

- **Visual engine on demand** — `syntetika-visual` tidak lagi dijalankan saat aplikasi dibuka.
  Engine mulai hanya ketika kamu membuka **View → Visual Output**, **View → OpenVJ**,
  **View → Projection Mapping**, atau tab **OpenVJ**. Sesi audio-only tidak membayar memori,
  CPU, atau konteks GPU visual sama sekali. `SYNTETIKA_VISUAL_ALWAYS=1` mengembalikan perilaku
  selalu-aktif.
- **Prioritas visual** — engine berjalan **BelowNormal** saat tersembunyi dan **Normal** saat ada
  permukaan visual (output, editor, mapping, tab OpenVJ). Audio dan UI tetap **High**, jadi
  render visual tidak lagi berebut CPU dengan audio.
- **Memory guard** — bila engine tersembunyi melewati **1,2 GB** private, komposisi visual
  disimpan lebih dulu lalu proses dihentikan; permintaan visual berikutnya memulai engine baru
  yang segar. `SYNTETIKA_VISUAL_IDLE_LIMIT_MB` menimpa batas itu.
- **Save aman tanpa engine** — menyimpan proyek saat engine visual mati tidak lagi melaporkan
  "visuals were not saved": `visuals/composition.json` di disk adalah versi terakhir.
- **Folder bermerek Syntetika** — default baru `~/Music/Syntetika Samples` dan
  `~/Documents/Syntetika Projects`. Folder `Nota Samples`/`Nota Projects` yang sudah ada
  di-rename sekali saat start, dan daftar recent project ikut diperbarui; kalau rename gagal,
  path lama dipertahankan. Log harian sekarang `syntetika-YYYYMMDD.log`.

## Perbaikan

- Jalur on-demand tidak bisa memulai engine karena `VisualEngineProcess.Current` baru diisi
  setelah proses berjalan. Sekarang instance dibuat saat aplikasi start, sehingga Visual
  Output/OpenVJ/mapping/tab OpenVJ selalu bisa menyalakan engine.

## Baseline di laptop referensi

i5-10310U, UHD 620, RAM 16 GB single-channel, 1080p60:

| Kondisi | Private memory engine visual |
|---|---|
| Aplikasi dibuka, belum ada visual | **0 MB** (proses tidak ada) |
| Visual Output dibuka (Eco) | ~280–350 MB, prioritas Normal |
| Visual Output ditutup | ~345 MB, prioritas BelowNormal, render off |
| Sesi panjang yang membesar > 1,2 GB saat tersembunyi | disimpan lalu dihentikan, mulai segar saat diminta |

## Clip editor: zoom dan per-clip loop (rebuild macOS + Windows)

DMG macOS 1.0.1 dan installer Windows 1.0.1 di-rebuild dari `main` yang sama dan menambahkan:

- **Kontrol zoom terlihat** di clip editor MIDI dan audio: `− / 100% / +`, klik persentase
  untuk fit width. MIDI mempertahankan **Fit notes (⇧F)**; audio punya chip **Fit**.
  Gesture ⌘/Ctrl + scroll tetap sama. Zoom-out MIDI berhenti di fit width.
- **Per-clip loop untuk MIDI Arrangement**: switch **Loop** di inspector sekarang berfungsi.
  Clip baru loop sepanjang panjangnya; tarik clip lebih panjang dan note/envelope volume
  berulang tiap periode. Note di seam dipotong lalu di-retrigger, periode dan switch tersimpan
  di project, dan semuanya satu langkah undo. Loop off = satu pass seperti sebelumnya.
  Batasan: CC/automation curve dan articulation change belum ikut berulang; audio clip dan
  Session slot tidak berubah.

## Koleksi drum Syntetika

- **20 kit Drum Rack kurasi** di folder **Syntetika** pada browser (Instr → Drum Rack → Syntetika).
- Tiga karakter: **Rock-Hard IDM**, **Glitch/IDM**, dan **Soft Acoustic**; 16 pad per kit
  mengikuti GM 36–51, tiga hat berbagi choke group.
- Kit adalah **resep**, bukan audio: WAV di-render di mesin saat pertama dipakai (~35 MB untuk
  20 kit). Kit factory lama (25) dan genre preset (20) tidak berubah — total 45 kit.
- Seluruh 720 pad kit diuji render di macOS: finite dan sesuai level.
- **Pass referensi Limbo Slice "Monolith"**: tujuh kit rock-hard disetel ulang dari stem drum
  (htdemucs) — Monolith v2 kick lebih tight/click-forward, snare mid-forward, hat lebih gelap;
  enam kit lain dibedakan lewat model, tuning, decay, drive/room/tape.
- **Pass decay (v2.1)**: kick Monolith t30 ≈ 112 ms, snare ≈ 208 ms (referensi snare 131–267 ms),
  room kit dinaikkan ke 0.3; transient tetap tight.
- **Monolith sampled layers**: kick, snare dan clap memakai one-shot yang Anda berikan
  (`monolith-kick/snare/clap.wav`, di-rename dan dinormalisasi ke -1/-2/-3.5 dB); 13 pad lain
  tetap sintesis.
- **Genre IDM** ditambahkan ke buku Random drum dan Random MIDI parts (21 genre): kick 16th
  syncopated, snare/ghost, hat 16th, perc metal, fill 4 bar — untuk menguji Monolith dengan
  karakter referensi (~140 BPM industrial/IDM).
- **Density 0 = basic**: hanya kick, snare/clap, closed/open hat; crash/ride, rim, perc, tom
  dan ghost tidak lagi ikut. Crash/ride diskalakan oleh Density; Variation 0 tanpa fill.

## Session clip length

- **Length** di strip clip editor Session sekarang dropdown: 1/2 beat, 1–32 bar, atau nilai
  bebas dalam beat. **Loop** mengubah switch slot yang sama dengan inspector.
- Panjang dibaca sebagai “2 bars” untuk bar penuh; nilai kustom tetap memakai bar.beat.16th.
- Perubahan langsung menyegarkan grid Session, piano roll, Pattern view, dan clip editor yang
  sedang terbuka.

## Visual openVJ di Session

- Slot yang punya visual menampilkan **frame diam samar** di belakang MIDI/waveform, garis
  tepi teal, dan nama sumber saat hover. Slot visual-only mendapat badge **VJ**.
- Still dirender **sekali** oleh engine openVJ, di-cache per hash, dan disimpan ke
  `visuals/thumbnails/` saat project disimpan. Tanpa engine, presence dibaca dari
  `visuals/composition.json` dan still terakhir tetap tampil.
- Klik kanan slot → **Update visual thumbnail** untuk render ulang (mis. live input).
- Engine tetap merender still saat jendela openVJ tersembunyi; frame lama dipertahankan saat
  effect diubah, jadi thumbnail tidak hilang/blank.
- **Perbaikan playback**: hash still memakai nilai dasar macro, bukan nilai audio-reactive
  per frame, sehingga show reaktif tidak memicu render still berulang dan playback tidak
  patah-patah. Library openVJ tidak lagi diproses saat editor tersembunyi.

## Branding, splash & What's New

- **Splash baru** mengikuti bahasa visual situs Syntetika: hitam `#050705`, aksen hijau
  neon `#8CFF32`, grid teknis, ring sinyal, corner bracket, dan tipografi uppercase.
  Tagline: *Audio and visuals, on the same beat.*
- Welcome screen dan What's New sekarang memakai **Syntetika Engine**, changelog Syntetika
  sendiri, dan release notes `1.0.1` — bukan riwayat Nota 0.60.x.
- Versi aplikasi yang tampil di splash/status bar memakai **1.0.1** (versi engine Nota tetap
  terpisah).
- What's New tetap muncul sekali setelah update ini walau versi 1.0.1 sudah pernah
  di-acknowledge, lewat fingerprint catatan.

## macOS

`Syntetika-Engine-1.0.1-arm64.dmg` — macOS 12+, Apple Silicon.

Yang berlaku di macOS:

- **Visual engine on demand** — `syntetika-visual` tidak dijalankan saat app dibuka; baru
  menyala ketika Visual Output, OpenVJ, Projection Mapping, atau tab OpenVJ dibuka.
  Sesi audio-only tidak memakai proses/memori/konteks GPU visual.
  `SYNTETIKA_VISUAL_ALWAYS=1` mengembalikan perilaku selalu-aktif.
- **Memory guard** — engine tersembunyi di atas 1,2 GB private disimpan lalu dihentikan;
  permintaan berikutnya memulai engine baru. `SYNTETIKA_VISUAL_IDLE_LIMIT_MB` menimpa batas.
- **Save aman tanpa engine** — menyimpan project saat engine mati tetap menyimpan
  `visuals/composition.json` tanpa pesan “visuals were not saved”.
- Pengaturan prioritas **BelowNormal/Normal** khusus Windows; di macOS proses visual memakai
  prioritas normal dari OS.

Diverifikasi di macOS: tanpa helper saat launch, dan dengan `SYNTETIKA_VISUAL_ALWAYS=1`
helper menyala serta tersambung ke bridge.

DMG ini **ad-hoc signed, belum notarized**. Saat pertama dibuka: klik kanan app → **Open** →
**Open**, atau System Settings → Privacy & Security → **Open Anyway**. Hanya Apple Silicon;
belum ada build Intel.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.1-x64.exe`.
2. Jalankan installer (tanpa hak admin), lalu buka **Syntetika Engine** dari Start Menu.
3. SmartScreen: **More info → Run anyway**.

Verifikasi SHA-256 **opsional** (hanya installer yang perlu diunduh):

```powershell
Get-FileHash .\Syntetika-Engine-Setup-1.0.1-x64.exe -Algorithm SHA256
```

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Instalasi macOS

1. Unduh `Syntetika-Engine-1.0.1-arm64.dmg`.
2. (Opsional) Verifikasi:

   ```bash
   shasum -a 256 Syntetika-Engine-1.0.1-arm64.dmg
   ```

3. Buka image, seret **Syntetika Engine** ke **Applications**.
4. Jalankan; bila macOS menolak, pakai langkah Gatekeeper di atas.

## Checksums

```
4cf0e01dc3be94642d868bfa16033bc082a50858bbd6945df90a44df8122ab65  Syntetika-Engine-Setup-1.0.1-x64.exe
f5806ada9525cc0ad268b87da285cc6c2c7ba98f050523cc52410dbc1dd4dc64  Syntetika-Engine-1.0.1-arm64.dmg
```
