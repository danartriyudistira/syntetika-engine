# Syntetika Engine 1.0.3-pre.36 — broader HTML shader loader (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.35**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Yang berubah

- **Loader HTML lebih luas.** Selain `const SRC = "..."`, sekarang didukung:
  - nama variabel lain: `fragmentShader`, `fragment_shader`, `fragmentSource`, `shader`,
    `frag`, `fs`, `glsl`, `code`;
  - blok GLSL di dalam halaman:
    `<script type="x-shader/x-fragment"> ... </script>`;
  - `<script>` yang isinya murni GLSL (`void main` / `gl_FragColor` / `mainImage`).
- **Pesan error jelas untuk Three.js.** Halaman seperti `Lights/index.html` sekarang
  menghasilkan pesan bahwa itu aplikasi JavaScript/Three.js, bukan shader Shadertoy —
  tidak lagi “no const SRC” yang membingungkan.
- **Status kompilasi.** Sebelum shader pertama kali dirender, status menampilkan
  “Compiling …”. Shader berat (mis. `microbes`) bisa butuh lama pada kompilasi GPU
  pertama; setelah itu render berjalan.
- Slider range tetap dipetakan ke `#define` yang dipakai shader dan muncul di clip editor.

## Pengujian

- Unit test parser: **3 PASSED** — `const SRC` + slider, `fragmentShader`/script tag,
  dan deteksi Three.js.
- `liquid-rainbow/index.html`: tetap 3 slider (`speed`, `steps`, `bands`) dan render.
- `microbes/index.html`: terimpor (0 slider karena halaman hanya punya tombol mic);
  kompilasi pertama lama, lalu render ~7 fps di 640×360 pada Intel UHD.
- `Lights/index.html`: error yang menjelaskan bahwa itu Three.js.

## Batasan

- Ini tetap **importer shader Shadertoy/WebGL2**, bukan browser tertanam. Three.js/HTML
  arbitrer membutuhkan Opsi B (WebView2) yang belum dikerjakan.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
61ce12e88171ae05656253b9a92887fff8a816964cbf9b54dfb7d3d906714a2c  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
