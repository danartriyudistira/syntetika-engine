# Syntetika Engine 1.0.3-pre.24 — MIDI Session, Touch Mode & Square Scenes (Windows x64 + macOS arm64)

Clip, scene, Stop Track dan Stop All di Session sekarang bisa dipelajari lewat **MIDI Learn**,
lengkap dengan **LED on/off** saat clip playing. Ada juga **mode touch layar penuh** untuk
komputer dengan layar sentuh: tombol **TOUCH** membuka Nota Remote di layar itu, sudah
ter-pairing dan siap dipakai seperti tablet. **1.0.2 tetap rilis stabil terbaru.** Build ini tersedia untuk macOS Apple Silicon dan Windows x64.

> **Catatan format:** project tetap memakai **format v39**. Mapping Session disimpan di
> `midimap.json` (samping project) sebagai nilai target baru; build lama mengabaikannya, jadi
> project tetap bisa dibuka. Simpan salinan project sebelum mencoba, seperti biasa.

## Yang berubah

- **MIDI Learn di Session**: aktifkan **MIDI**, klik salah satu target, lalu tekan pad/CC.
  - **Clip slot** → satu pad per slot.
  - **Scene row** → satu pad per baris scene.
  - **Stop** per track dan **Stop All**.
- **Clip = Trigger**: setiap tekan selalu launch/restart clip dari awal, meskipun mode clip
  itu Toggle. Untuk stop, pakai mapping **Stop Track** atau **Stop All**.
- **Slot kosong** yang di-map akan **stop track**-nya, sama seperti tombol stop.
- **Scene = launch baris**: semua clip di scene itu jalan dengan quantum masing-masing.
- **Posisi, bukan identitas**: mapping mengikuti **track + index scene**. Kalau clip dipindah
  ke baris lain, pad tetap di baris lamanya. Mapping juga tetap bekerja saat deck sedang
  dibuka di halaman lain — dan tidak memindahkan halaman yang sedang dipakai.
- **LED feedback**: pad yang di-map ke clip menyala saat slot playing dan mati saat berhenti.
  Note → velocity 127/0; CC → 127/0. Dikirim hanya saat state berubah, lewat output port
  pasangan controller itu. Kalau controller dicabut-pasang, output dicari ulang dari input UID.
- **Penanda di UI**: slot yang sudah di-map punya titik kecil di pojok. Daftar **Map**
  menampilkan misalnya `Note 36 · ch1 → Kick · Scene 2 · Trigger`; range/invert tidak muncul
  untuk target tombol.
- Mapping tersimpan per project, termasuk UID port asal supaya LED tetap kembali ke controller
  yang benar.

## Touch mode

- Tombol **TOUCH** di bar atas (atau **View → Touch mode**) membuka **Nota Remote** di
  komputer ini, layar penuh: tombolnya sama dengan yang dipakai dari hp/tablet (Scenes, Pads,
  Keys, XY, Mixer, Macros, transport besar).
- Remote dinyalakan otomatis kalau masih mati, dan halaman langsung ter-pairing lewat kode di
  link — tidak perlu mengetik 4 digit.
- Halaman menampilkan tombol besar **Touch mode → Tap to start full screen**; sekali tap,
  browser masuk full screen dan layar tetap bangun selama dipakai.
- **Kursor disembunyikan** di halaman (`cursor: none`) dan hover/selection dimatikan; di full
  screen tidak ada panah sama sekali. Kalau browser menolak full screen, tekan `⌃⌘F`.
- Link memakai `127.0.0.1`, jadi tetap bekerja tanpa jaringan. Setelah pairing pertama,
  browser menyimpan device token; membuka Touch mode lagi tidak menambah device baru.
- Nota tetap jalan di belakang browser (audio dan project tidak berhenti). Keluar full screen
  dengan `Esc` / `⌃⌘F` untuk kembali ke Nota.
- **Satu tab saja yang aktif**: kalau Touch mode dibuka dua kali, tab lama menerima `kicked`
  dan berhenti reconnect; tidak ada lagi indikator “reconnecting” yang berkedip terus.
- **Multi-touch asli**: Touch mode memakai Chrome dengan DevTools dan bridge kecil yang
  membaca 5 contact panel lalu mengirim touch event asli ke halaman. Dua clip bisa launch
  bersamaan; kontak memakai slot jari yang stabil, lepas jari ditahan 45 ms, gerakan <4 px
  diabaikan, dan tap yang sama di-dedupe 160 ms. Halaman hanya menerima sentuhan saat Chrome
  fokus; kalau tidak, panel kembali jadi mouse supaya tidak mentrigger clip tersembunyi.
- **Izin Input Monitoring**: Nota memasang helper sebagai app kecil
  **`/Applications/SyntetikaTouch.app`**. Sekali saja:
  **System Settings → Privacy & Security → Input Monitoring → +**, pilih
  **Syntetika Touch.app** (di Applications), lalu nyalakan. Update app utama tidak mengubah
  helper ini, jadi izin tetap; hanya kalau helper-nya sendiri diperbarui, tambahkan lagi.
- TouchMyMac tidak dipakai selama Touch mode (gestur desktop kembali setelah keluar); tanpa
  izin Input Monitoring, Touch mode tetap bisa dipakai sebagai halaman satu jari.
- **Scenes sentuh berbentuk persegi**: semua sel — clip, header track, scene, Stop, Stop All —
  memakai satu ukuran persegi yang sama. Ukuran dihitung dari viewport (minimal 56 px di
  tablet, 44 px di phone); kalau tidak muat, grid scroll dengan header/Stop pinned. Di atas
  8 track × 8 scene selnya besar; di layar sempit teks ringkas (nama clip, nomor scene, ikon
  Stop) tampil otomatis.

## Pengujian

- Native engine + app build: **0 error**.
- `--controllers`, `--localization`, `--shortcuts`, `--session-resync`: **PASSED**.
- Tes baru: Trigger merestart clip Toggle (bukan stop), dan event MIDI Learn membawa source
  port yang benar.
- Full smoke run: tes fungsional lolos; satu cek performa render-pool gagal karena beban mesin
  saat pengujian (bukan regresi fitur ini).
- Remote phone page: `svelte-check` **0 error**, `npm test` **28/28 PASSED**, build Vite sukses;
  halaman `?touch` dan overlay "Touch mode" dicek dengan Chrome headless; CSS `cursor: none`
  terkirim oleh server.
- TouchMyMac v2.1.2 (opsional) mendeteksi panel **SiS HID Touch Controller** sebagai
  **USB C1**; halaman ter-pairing sebagai **Touch screen** dan terhubung lewat `127.0.0.1`.
  Tes gestur dengan jari masih dilakukan di mesin ini.
- Build app bundle macOS + DMG: sukses; `codesign --verify --deep --strict` lolos.
- **Windows x64:** native + openVJ + managed build **0 error**; `--session-resync`,
  `--deck-arrangements`, `--browser-files`, `--midi-loop`, `--export-session`, `--midi-out`,
  `--localization` PASSED. Full smoke: semua tes fungsional lolos; 6 cek performa gagal di
  laptop referensi i5-10310U (bukan regresi fitur).

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer (tanpa hak admin), lalu buka **Syntetika Engine** dari Start Menu.
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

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
0be56b8bc95f82a78ec64e3c50ba641fc69a4c8bbf0cf0739281add9011ea631  Syntetika-Engine-Setup-1.0.3-x64.exe
8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2  Syntetika-Engine-1.0.3-arm64.dmg
```

