# Syntetika Engine 1.0.3-pre.29 — .nota COM handler (Windows x64)

Pre-release lanjutan dari **1.0.3-pre.28**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Yang berubah

- **Handler menu `.nota` berbasis COM**: `SyntetikaShell.dll` mengimplementasikan
  `IExplorerCommand` (plus `IObjectWithSelection` dan `IInitializeCommand`). Installer
  mendaftarkan CLSID dan menambahkan `ExplorerCommandHandler` ke verb
  `Directory\shell\SyntetikaEngine`.
- **Menu klasik** memakai handler ini; judul, ikon, tooltip, dan aksinya diambil dari DLL.
  `GetState` hanya mengaktifkan item untuk folder yang namanya berakhiran `.nota`, jadi menu
  tetap konsisten meski `AppliesTo` diabaikan shell.
- **Menu modern Windows 11 belum aktif**: Windows 11 hanya menampilkan `IExplorerCommand`
  dari **sparse MSIX bertanda tangan**, bukan dari registry. Sudah diuji: registry saja tidak
  memunculkan item di menu modern. Untuk sekarang pakai **Show more options** (menu klasik).
  Handler dan CLSID-nya sudah siap dipakai bila paket MSIX bertanda tangan ditambahkan nanti.
- Root instalasi kini **19 file** (termasuk `SyntetikaShell.dll`); engine tetap di `engine\`.

## Pengujian

- Instalasi all-users ke `C:\Program Files\Syntetika Engine` via UAC: **exit 0**.
- CLSID terdaftar di HKLM, `InprocServer32` menunjuk `SyntetikaShell.dll` di folder app.
- Aktivasi COM langsung: `CoCreateInstance` **S_OK**, `GetTitle` =
  **"Open with Syntetika Engine"**, `GetState` = enabled untuk `demo.nota` dan hidden untuk
  folder biasa.
- `Invoke` membuka launcher dari folder instalasi dan app berjalan dari
  `C:\Program Files\Syntetika Engine\Nota.App.exe`.
- Root 19 file, `engine\nota_engine.dll` + `engine\nota-scanworker.exe`, `visual\`,
  `tools\ffmpeg`; app, audio 48 kHz, project, dan visual tetap jalan.
- Menu modern diuji dengan UI Automation: item belum muncul (sesuai batasan MSIX di atas).

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
a9d74eaade067ee3bd88845da92a478c5bb8f0c98762d428851850a1a2034971  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
