# Acceptance — Syntetika Engine 1.0.3-pre.37 (macOS arm64)

Tanggal: **3 Desember 2026**. Build yang diuji: DMG `Syntetika-Engine-1.0.3-arm64.dmg`
(117.500.872 byte, SHA-256 `8da1e7f034690b43557e0dc21ddbffa0ec045fbf9d6238b64e41cc2fa9aee121`),
dipasang di `/Applications/Syntetika Engine.app` dan dijalankan di Mac Apple M1.

Ini build macOS pertama sejak **pre.24**, jadi pengujian mencakup jalur 1.0.3 penuh
(Pack & Compact, Cleanup, MIDI, touch Scenes, Session, openVJ) dan bukan hanya regresi
build macOS.

## Hasil otomatis

| Suite | Hasil |
|---|---|
| Full smoke test | **PASSED** |
| `--midi-out` | **PASSED** |
| `--midi-learn` | **PASSED** |
| `--midi-part` | **PASSED** |
| `--midi-source` | **PASSED** |
| `--compact` | **PASSED** |
| `--cleanup` | **PASSED** |
| `--controllers` | **PASSED** |
| `--session-resync` | **PASSED** |
| `--track-monitor` | **PASSED** |
| `--remote` | **PASSED** |
| `--history` | **PASSED** |
| `--bundle` | **PASSED** |
| `--container` | **PASSED** |
| `--localization` | **PASSED** |
| openVJ HTML shader unit tests | **3 PASSED** |

## Runtime aplikasi

- Aplikasi start, engine audio **48 kHz**, tanpa crash.
- `PetengRasa.syntetika` terbuka dengan **0 warning**.
- Transport play/stop/seek bekerja; meter track menunjukkan sinyal saat play.
- Session: launch scene 2 menyalakan 6 track; stop semua menghentikan clip setelah
  pembaruan UI; mute/unmute track bekerja.
- Export master 8 beat menghasilkan WAV **48 kHz, 2 kanal, float32, 4,615 detik**.
- Second launch saat aplikasi sudah berjalan memunculkan instance yang sama (PID tidak
  bertambah) dan membuka project dengan **0 warning**.
- Bundle ditandatangani ad-hoc; verifikasi `codesign --deep --strict` lolos.

## MIDI (CoreMIDI nyata)

Pengujian memakai **virtual MIDI source/destination** CoreMIDI, bukan synth fisik:

- Port `Acceptance Source` muncul otomatis tanpa restart.
- Note-on dari port tersebut masuk ke aplikasi dan tercatat di MIDI activity/log
  (`Note 60–64 ch1 v100`).
- Hot-unplug port tercatat `Controller gone`, aplikasi tetap berjalan.
- `--midi-out` (enumerasi output, clip Arrangement, clip Session) lolos dengan port uji.
- Settings → MIDI **outputs** belum diuji lewat GUI pada sesi ini; jalur enumerasi output
  sudah dicakup suite `--midi-out`.

## Pack & Compact (project nyata)

Salinan `PetengRasa.syntetika` (sudah pernah dipadatkan) diproses ulang:

- **143.572.352 → 143.566.276 byte**; 1 versi lama dihapus.
- `unzip -t` bersih, tanpa error.
- Sampel di dalam container terverifikasi **PCM 24-bit, 44,1 kHz, stereo**.
- Container hasil compact dibuka aplikasi dengan **0 warning**.
- Karena sumber sudah 24-bit, konversi audio tidak terjadi pada salinan ini; konversi
  32→24-bit dicakup suite `--compact`.

## Settings → Cleanup

- Scan menemukan **754.271.468 byte** yang bisa dibersihkan di mesin uji.
- Pembersihan cache `thumbs`, `analysis`, dan `touch` membebaskan
  **171.499.101 byte / 186 file**, tanpa kegagalan.
- Folder `recovery`, `models`, dan `projects` tetap berstatus protected dan tidak disentuh.

## Touch Scenes (Nota Remote)

Diuji dengan Chrome headless pada viewport 1280×800, pairing empat digit, mode `?touch`:

- Grid menampilkan **8 lane track** dan 24 scene; header track, kolom Stop, dan label
  scene tetap terlihat saat grid digeser.
- Scroll **dua sumbu** bekerja (horizontal 0→520 px, vertikal 0→180 px).
- Sel otomatis ±69 px; tombol **+** memperbesar sel (117 px), dan ukuran tetap sama
  setelah reload halaman.
- Tombol nilai mengembalikan ke **Auto** (±61 px pada viewport ini) dan pilihan Auto
  juga bertahan setelah reload.
- Pairing perangkat uji dihapus kembali dari daftar Remote setelah pengujian.

## openVJ / visual

- `syntetika-visual` start dari app, connect ke bridge, dan mengirim layout 8 track / 7 scene.
- Output window tampil; resolusi output tercatat **100% (2160×1080)**.
- Render berjalan **30 fps**, render on, drops 0, tanpa error di `visual-engine.log`.
- Sinkronisasi clip video/audio tercatat `drift` sekitar **27 ms** pada posisi stabil
  (115 ms pada frame awal), tanpa error decode.
- Thumbnail/still Session diminta dan dihasilkan (`slot still done`).
- Import HTML shader diuji lewat unit test parser (3 kasus), bukan lewat dialog UI.

## Yang belum tercakup

- Synth/IAC fisik dan kabel MIDI nyata (hanya virtual CoreMIDI).
- Syphon ke OBS/Resolume dan Projection Mapping.
- Multi-touch di layar sentuh fisik.
- Import HTML shader lewat UI dan pemutaran ProRes/WebM.
- Notarization/Developer ID; build tetap ad-hoc.

## Catatan

- Satu `Audio dropout #1` muncul saat berpindah project di bawah beban build/kompaksi;
  tidak berulang pada play normal dan tidak disertai crash.
- Layar mesin uji tidak tersedia untuk screenshot penuh, jadi verifikasi visual memakai
  log engine, status proses, dan screenshot headless Nota Remote.


## Tindak lanjut — perbaikan audio dropout (3 Desember 2026)

Dropout pertama pada project besar yang memakai banyak clip warped (LiveORASIS: 90 clip
Session) ternyata bukan sekadar beban sistem. Project load menunda pembuatan cache warp;
saat pertama kali Play, clip yang belum punya cache menjalankan **live stretcher di audio
thread**. Sembilan puluh stretch realtime dalam blok pertama melewati deadline device dan
memicu xrun.

Perbaikan:

- Live stretcher hanya dipakai bila sudah ada cache yang **stale** (mis. setelah perubahan
  BPM). Clip yang belum punya cache tetap diam sampai background build memasang cache-nya,
  sesuai perilaku yang sudah didokumentasikan.
- Background warp builder berjalan dengan **utility QoS** dan memproses potongan 4096 frame
  dengan jeda 1 ms, sehingga tidak menahan core/audio bandwidth saat playback.

Hasil setelah perbaikan:

- LiveORASIS: Play pertama dari keadaan diam = **0 xrun** (sebelumnya selalu +1).
- `--tempo` dan `--tempo-live`: **PASSED** (perubahan BPM tetap memakai live stretch).
- `--perf` dijalankan sendiri: **PASSED**. Full smoke hanya bisa gagal di gate performa
  saat mesin sedang sibuk dengan Chrome/Spotlight; gate itu sensitif beban.
- MIDI hardware nyata: **JT-4000 MICRO** terdeteksi sebagai input dan note masuk ke engine.
- Syphon dikonfirmasi berjalan oleh pengujian pengguna di mesin ini.
