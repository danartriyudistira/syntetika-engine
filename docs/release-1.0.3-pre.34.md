# Syntetika Engine 1.0.3-pre.34 — local HTML shader import (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.33**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Fitur baru

- **Sources → HTML shader…**: pilih file HTML lokal (mis.
  `C:\Users\holut\shaders\liquid-rainbow\index.html`). openVJ membaca shader
  Shadertoy/WebGL2 di dalamnya (`const SRC = "..."`) dan menulis generator ISF native ke
  `Documents\openVJ\Effects`.
- **Slider ikut terbawa**: kontrol `<input type="range">` dipetakan ke `#define` yang dipakai
  shader dan menjadi input ISF. Slider muncul di clip editor openVJ dan di tab OpenVJ Nota.
- Shader langsung dimasukkan ke slot yang dipilih (atau slot kosong pertama) dan dijalankan.
  Kalau tidak ada slot, sumber tetap masuk ke **Sources** untuk dipakai nanti.
- Contoh `liquid-rainbow` menghasilkan tiga slider: **speed**, **steps**, **bands**.

## Batasan

- Ini adalah **importer shader**, bukan browser tertanam. HTML/Three.js/JavaScript
  arbitrer belum dijalankan.
- Select yang dipakai di preprocessor (`#if PALETTE`, `#if WRAP_SPECTRUM`) tetap memakai
  nilai `#define`-nya; yang diekspos adalah slider range.

## Pengujian

- Unit test parser: slider `speed/steps/bands` terdeteksi, `PALETTE` yang dipakai di
  `#if` tetap sebagai `#define`, dan ISF yang dihasilkan memuat tiga input.
- Binary **instalasi** dijalankan dengan `OPENVJ_HTML_TEST=liquid-rainbow/index.html`:
  `HTML test Liquid Rainbow (3 inputs) loaded=true`, clip aktif sebagai
  `isf:html-liquid-rainbow-...`, tidak ada error kompilasi.
- Snapshot clip editor menampilkan slider **speed 1.00**, **steps 8**, **bands 50**;
  preview/output merender Liquid Rainbow.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
04279212cb7c803ecfd57fe8a3599e13dc83a1318acff48594519b91e3539a8d  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
