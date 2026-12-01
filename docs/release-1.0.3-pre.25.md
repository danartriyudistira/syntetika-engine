# Syntetika Engine 1.0.3-pre.25 — pack, cleanup & MIDI out (Windows x64)

Pre-release lanjutan jalur **1.0.3**. Build **Windows x64** tersedia sekarang; DMG macOS
pre.25 menyusul dari mesin Mac (macOS terbaru tetap **1.0.3-pre.24**). **1.0.2 tetap rilis
stabil terbaru.**

## Yang baru sejak pre.24

- **File → Pack & Compact Project…** — pemadatan project `.syntetika` ala Blender: simpan
  versi sekarang + versi berbintang, buang sisanya, hapus audio/state yang hanya dipakai versi
  lama, dan opsional tulis ulang sampel sebagai **24-bit PCM** (~25% lebih kecil, tetap
  transparan). Proses di salinan sementara terverifikasi lalu menggantikan container; project
  yang sudah dipadatkan tetap 24-bit pada save berikutnya. Juga ada di menu History dan
  right-click tab Projects. Uji: PetengRasa **670 MB → 143 MB**.
- **Settings → Cleanup** — satu halaman untuk ruang di luar installer: working copy, staging,
  log, cache visual/analisis, cache Chrome Touch mode, dan render drum-kit/Mosaic/Grain yang
  bisa dibuat ulang. Hanya yang aman dibuang yang dihapus; crash snapshot, model AI dan folder
  Projects ditampilkan tetapi dipertahankan. Ada switch pembersihan otomatis saat quit bersih.
- **MIDI output di Settings → MIDI** — daftar semua tujuan (synth hardware, port virtual,
  output controller), jumlah track yang di-route, tombol **Test note**, dan **Refresh**.
- **`.syntetika` sebagai document type macOS** — ikon project muncul di Finder dan double-click
  membuka project (macOS mengirimnya sebagai open-file event).
- **Touch Scenes** — sel persegi mengikuti sumbu lane (target 8 lane) dan tidak lagi mengecil
  karena banyak scene; kedua sumbu scroll dengan header/Stop pinned. Pill **− / +** di kanan
  bawah mengubah ukuran sel (sampai 320 px) dan diingat per perangkat; angka di tengah kembali
  otomatis.

## Perbaikan

- **Pad MIDI Learn berbunyi setiap tekan** — note source sekarang trigger di setiap note-on
  (sebelumnya latch menelan tekan berikutnya); CC/gamepad tetap sekali per crossing.
- **Mapping mengikuti track, bukan posisinya** — `midimap.json` menyimpan track id stabil
  (dengan index hanya sebagai fallback file lama); reorder track tidak memindahkan pad.
- **Target Learn yang tertunda dibersihkan saat project berubah**, sehingga pesan setelah
  buka/buat project tidak bisa mengikat kontrol milik project sebelumnya.
- **MIDI out eksternal melepas note Session** — stop/ganti clip, mute/solo, atau hapus track
  mengirim all-notes-off ke output hardware; tidak ada lagi note menggantung sampai Stop.
- **Pengawasan port MIDI lebih murah dan tahan banting** — cek port maksimal sekali per detik
  di macOS, koneksi CoreMIDI gagal tidak lagi terdaftar sebagai port hidup, kegagalan
  client/port dibersihkan, dan satu port RtMidi yang sibuk tidak menghentikan input lain.
- **Touch mode dua tab** mempertahankan satu koneksi (tab lama diminta berhenti reconnect).
- **Copy section to Session** mengikuti penomoran scene lokal Session dan mengelompokkan per
  deck; **New scene** masuk ke deck yang sedang dibuka.
- **Switch deck ditolak saat recording**, dan edit konten section (move/duplicate/delete with
  content) dinonaktifkan saat project punya lebih dari satu deck.

## Pengujian

- Windows: native + openVJ + managed build **0 error**.
- `--cleanup`, `--midi-learn`, `--compact`, `--midi-out` **PASSED**.
- Full smoke: semua tes fungsional lolos; gate performa gagal karena baterai 20% dan CPU
  terkunci **802 MHz** di laptop referensi i5-10310U (bukan bug fungsional).
- macOS pre.25: menyusul di build Mac.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer (tanpa hak admin), lalu buka **Syntetika Engine** dari Start Menu.
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
73932669cc2d7dd40e4e93b113391bf00b84695c9cbcb45e36b904591860e8be  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
