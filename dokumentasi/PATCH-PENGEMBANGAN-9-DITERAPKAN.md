# Patch Pengembangan 9 — Diterapkan, Belum Dibuild

Tanggal: 31 Desember 2026 dini hari WIB.
Perintah Idin: patch boleh dimasukkan, build tetap ditahan sejak Gerbang E,
belum ada perintah gas build. Unity tidak dijalankan, APK tidak dibuat,
versi tidak dinaikkan (tetap 0.8.3 code 32).

## Patch
- `midnight-rush-pengembangan-9-FIX_0_e6jd.zip` — 418.450 byte, 230 file.
- F0–F12: save v5 migrasi v4, rematch 15 Raja, 6 tantangan kelas,
  3 kontrak sulit, rekor pribadi, ghost, heat per mobil, pursuit breaker,
  impound, damage lanjutan, cuaca dinamis, cloud sync + multiplayer
  (rancangan/logika saja, tanpa layanan/netcode).
- 229 tes logika lulus menurut laporan patch user
  (`docs/LAPORAN-PATCH-PENGEMBANGAN-9.md` di dalam zip).
- Rust tidak dipakai (pilihan A, C# dulu), `MR_RUST_CUACA` tetap mati.

## Penerapan
- Backup sebelum pasang:
  `backup-sebelum-pengembangan9/scripts-sebelum-p9.tar.gz`.
- Isi `project/` patch ditimpa ke `~/workspace/midnight-rush/project/`
  tanpa penghapusan aset. Baru: `Scripts/Pengembangan9/` 15 file .cs +
  `Resources/Pengembangan9/` 6 JSON. Berubah: 11 file
  (CarPhysics, Game, BootstrapGerbangB, MRJelajah, MRSaveV2,
  BootstrapGerbangC, MRKontrakKejaran, BootstrapGerbangD, MRHeatLanjut,
  BootstrapGerbangEDamage, BootstrapGerbangEModif).
- Laporan patch tidak menyebut file lama yang harus dihapus; tidak ada
  yang dihapus. Tidak ada kelas ganda baru (MRSaveV5/MREndgame/MRGhost/
  MRHeatPerMobil/MRCuacaDinamis masing-masing 1 definisi).
- Patch tidak berisi `UniversalRenderPipelineGlobalSettings.asset`;
  stripping dipertahankan (`m_StripUnusedVariants: 1`).
- `ArenaCikampek/` + `MRReal/` utuh.

## Audio
- `Resources/Audio/` utuh 36 file (di luar .meta), `MRAudioPack.cs`
  tidak ditimpa.
- File patch tidak membawa hook audio, jadi hook disambungkan ulang via
  merge 3-arah (basis patch Gerbang E): Game.cs 21 titik,
  BootstrapGerbangB 1, MRJelajah 1 — bersih tanpa konflik.
- Hook kejaran polisi di `MRKontrakKejaran.cs` sudah ada di patch user
  (6 referensi MRAudio), dipertahankan.
- Gameplay tidak diubah.

## Status
Siap build, menunggu perintah gas dari Idin. Build nanti sekalian
Gerbang E + Pengembangan 9, versi dinaikkan saat itu.
Belum terverifikasi di Unity/HP (sesuai laporan patch user sendiri).
