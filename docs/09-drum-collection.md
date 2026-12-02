# Koleksi drum Syntetika (batch 1)

20 kit Drum Rack di folder **Syntetika** pada browser (Instr → Drum Rack → Syntetika).
Semua kit adalah **resep** yang di-render menjadi WAV di mesin user saat pertama dipakai —
tidak ada audio yang ikut di installer.

- Kode: `src/nota/src/managed/Nota.Infrastructure/Kits/KitCatalog.Syntetika.cs`
- **Monolith** memakai tiga one-shot embedded untuk kick, snare dan clap
  (`Kits/Samples/monolith-kick|snare|clap.wav`, sampel dari user). Pad lain tetap resep sintesis.
- Tes: bagian *Factory drum kits* di `tests/Nota.SmokeTest` (struktur, overlap, render, identify)
- Render di mesin ini: 20 kit ≈ 35 MB (semua 45 kit ≈ 102 MB), di background saat start.

## Cara audisi

1. Buka browser **Instr**, buka **Nota Drum Rack** (atau Nota Rhythm), lalu folder **Syntetika**.
2. Pilih kit — browser memutar audisi otomatis (pola delapan voice).
3. Untuk uji musikal: drag kit ke track / ganti kit di header Drum Rack, lalu mainkan pola
   milikmu (4-on-floor, breakbeat, atau pattern 16th).
4. Tandai di tabel: **lolos** / **revisi** + catatan (contoh: "kick kurang sub", "hat terlalu panjang").

## Daftar kit

| # | Kit | Keluarga | Karakter | Untuk | Status |
|---|---|---|---|---|---|
| 1 | Monolith | Rock-Hard IDM | Kick terdrive, snare retak, metal | Drop/peak, riff berat | revisi 2 |
| 2 | Iron Lung | Rock-Hard IDM | Boom analog panjang, tom dalam, room | Breakdown, bagian rock | revisi 1 |
| 3 | Concrete | Rock-Hard IDM | Kering, tight, tanpa room | Groove cepat, teknis | revisi 1 |
| 4 | Furnace | Rock-Hard IDM | Saturasi maksimal, snare berisik | Klimaks, noise | revisi 1 |
| 5 | Rivet | Rock-Hard IDM | Mekanis, metal pendek | Pattern 16th, drive | revisi 1 |
| 6 | Hammer | Rock-Hard IDM | Backbeat rock, tom rendah, china | Bagian rock | revisi 1 |
| 7 | Blackout | Rock-Hard IDM | Sub gelap, tape, metal sparse | Intro/tension | revisi 1 |
| 8 | Opacity | Glitch / IDM | Klik tight, zap, kering | Signature glitch | belum |
| 9 | Vector | Glitch / IDM | Blip staccato, high-pass | Pattern cepat | belum |
| 10 | Strobe | Glitch / IDM | Noise burst, gated | Aksen/transisi | belum |
| 11 | Static | Glitch / IDM | Crushed, bit-reduced | Tekstur, breakdown | belum |
| 12 | Servo | Glitch / IDM | Block/relay robotik | Groove mekanis | belum |
| 13 | Glitchline | Glitch / IDM | Metal berdering, gated | Interlude | belum |
| 14 | Telemetry | Glitch / IDM | Data click, tinggi, kecil | Layer detail | belum |
| 15 | Soft Room | Soft Acoustic | Beater lembut, brush, room | Ballad, intro | belum |
| 16 | Brushed | Soft Acoustic | Brush, wire lembut, ride | Jazz/akustik | belum |
| 17 | Parlor | Soft Acoustic | Room kecil, mallet, hand drum | Akustik intim | belum |
| 18 | Linen | Soft Acoustic | Felt, airy, sangat lembut | Understatement | belum |
| 19 | Paper | Soft Acoustic | Tekstur kertas, woodblock | Ghost note | belum |
| 20 | Plush | Soft Acoustic | Hangat, roomy, ekor panjang | Outro, pad rhythm | belum |

## Pass referensi (29 Nov)

Tujuh kit rock-hard disetel ulang memakai **Limbo Slice — Monolith** sebagai referensi:
stem drum dipisah dengan htdemucs, one-shot kick/snare diekstrak dan diukur (f0, T30,
spectral centroid, band low/mid/high). Monolith v2: kick lebih tight dan click-forward,
snare mid-forward, hat noise lebih gelap, anvil lebih pendek. Enam kit lain dibedakan lewat
model kick/snare/hat, tuning, decay, drive, room dan tape — bukan sekadar angka kecil.
Status "revisi 1/2" menunggu audisi telinga. Pass decay v2.1 menyesuaikan t30 kick/snare dengan hit referensi.

## Catatan teknis

- 16 pad per kit mengikuti GM map (36–51); tiga hat berbagi choke group 1.
- Tiap kit punya enam nama pad sendiri (37, 39, 40, 47, 48, 50) supaya `Identify()` tidak
  ambigu dan maksimal berbagi 10 pad dengan kit lain.
- Kit dipakai bersama oleh Drum Rack dan Nota Rhythm; folder Syntetika muncul di keduanya.
- Kit factory lama (25) dan genre preset (20) tidak berubah.

## Validasi mesin (2 Des 2026)

`Nota.SmokeTest --audition` merender **semua 45 kit** (20 Syntetika + 25 factory lama)
sebagai Drum Rack dan Nota Rhythm: **tidak ada yang silent**, worst render **995 ms**
(1543 preset lain juga audible). Ini validasi mesin, bukan audisi telinga: status
**lolos/revisi** di tabel tetap menunggu keputusan user setelah mendengar di browser.
