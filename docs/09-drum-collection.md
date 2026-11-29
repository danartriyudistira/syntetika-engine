# Koleksi drum Syntetika (batch 1)

20 kit Drum Rack di folder **Syntetika** pada browser (Instr → Drum Rack → Syntetika).
Semua kit adalah **resep** yang di-render menjadi WAV di mesin user saat pertama dipakai —
tidak ada audio yang ikut di installer.

- Kode: `src/nota/src/managed/Nota.Infrastructure/Kits/KitCatalog.Syntetika.cs`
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
| 1 | Monolith | Rock-Hard IDM | Kick terdrive, snare retak, metal | Drop/peak, riff berat | belum |
| 2 | Iron Lung | Rock-Hard IDM | Boom analog panjang, tom dalam, room | Breakdown, bagian rock | belum |
| 3 | Concrete | Rock-Hard IDM | Kering, tight, tanpa room | Groove cepat, teknis | belum |
| 4 | Furnace | Rock-Hard IDM | Saturasi maksimal, snare berisik | Klimaks, noise | belum |
| 5 | Rivet | Rock-Hard IDM | Mekanis, metal pendek | Pattern 16th, drive | belum |
| 6 | Hammer | Rock-Hard IDM | Backbeat rock, tom rendah, china | Bagian rock | belum |
| 7 | Blackout | Rock-Hard IDM | Sub gelap, tape, metal sparse | Intro/tension | belum |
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

## Catatan teknis

- 16 pad per kit mengikuti GM map (36–51); tiga hat berbagi choke group 1.
- Tiap kit punya enam nama pad sendiri (37, 39, 40, 47, 48, 50) supaya `Identify()` tidak
  ambigu dan maksimal berbagi 10 pad dengan kit lain.
- Kit dipakai bersama oleh Drum Rack dan Nota Rhythm; folder Syntetika muncul di keduanya.
- Kit factory lama (25) dan genre preset (20) tidak berubah.
