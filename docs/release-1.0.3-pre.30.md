# Syntetika Engine 1.0.3-pre.30 — installer shell-restart fix (Windows x64)

Perbaikan penting untuk **1.0.3-pre.29**. Build **Windows x64** tersedia; DMG macOS
terbaru tetap **1.0.3-pre.24**. **1.0.2 tetap rilis stabil terbaru.**

## Perbaikan utama

- **Installer tidak boleh meninggalkan Explorer mati.** Saat memperbarui
  `SyntetikaShell.dll`, Restart Manager dapat menutup Windows Explorer karena DLL itu sedang
  dipakai. Pre.29 memakai `RestartApplications=no`, sehingga Explorer tidak dinyalakan lagi:
  taskbar dan Alt+Tab hilang, dan jendela fullscreen apa pun menjadi jebakan.
- Sekarang `RestartApplications=yes`. Sebagai jaring pengaman, `[Code]` memeriksa
  `Shell_TrayWnd` setelah instalasi; jika taskbar masih hilang, installer menjalankan
  `explorer.exe` sendiri. Shell tidak pernah ditinggal mati.

## Pengujian

- Explorer dimatikan paksa lewat **Restart Manager API** (persis kondisi yang membuat shell
  hilang): taskbar = 0, proses Explorer = 0.
- Installer all-users dijalankan dalam kondisi itu: **exit 0**, taskbar kembali,
  Explorer hidup lagi (pid baru), root instalasi tetap 19 file.
- Instalasi normal dengan Explorer hidup tetap berjalan tanpa membuka jendela Explorer
  tambahan.

## Catatan insiden

Log aplikasi berhenti di sesi 11:04; tidak ada proses/log Syntetika saat layar terkunci.
Yang tercatat: Restart Manager menutup **Windows Explorer** pukul 11:04 dan tidak
menyalakannya kembali; hard reset tercatat pukul 11:26:58. Jadi penyebabnya adalah shell
yang hilang setelah update, bukan render visual.

Jika hal serupa terjadi lagi tanpa installer: **Ctrl+Alt+Del → Task Manager → Run new task →
`explorer.exe`**. Untuk GPU hang, **Win+Ctrl+Shift+B** me-reset driver grafis.

## Instalasi Windows

1. Unduh `Syntetika-Engine-Setup-1.0.3-x64.exe`.
2. Jalankan installer, setujui UAC untuk memasang ke **Program Files** (atau pilih
   *install for me only*).
3. SmartScreen: **More info → Run anyway**.

Persyaratan: Windows 10/11 x64. Tanpa .NET/VC++/FFmpeg terpasang pun jalan.

## Checksums

```
ce38805a20ab301c924206171d68364bf0add4787373f1f17cbdc7b69ea8cece  Syntetika-Engine-Setup-1.0.3-x64.exe
```

macOS masih memakai DMG pre.24:
`8c769703a2af596521a09768b66dc7189842eb0bdb5f0d8b3a9653ed8b5af6f2`.
