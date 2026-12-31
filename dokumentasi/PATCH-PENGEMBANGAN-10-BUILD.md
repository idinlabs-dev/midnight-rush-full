# Patch Pengembangan 10 — Build Gabungan Gerbang E + P9 + P10, v0.9.0

Build sekali jalan perintah Idin 31 Des 2026 ("setelah pengembangan 10 beres
satuin sama semua yang tadi belum dibuild biar build sekalian"), tanpa QC.

- APK: `build/midnight-rush-v0.9.0.apk` — **156.950.499 byte**, versi
  **0.9.0 code 33** (aapt2 terverifikasi), arm64 IL2CPP, GLES3, ASTC.
- Drive: https://drive.google.com/file/d/1Zpwy0o8YAALRtTLxZEWoscGPeozpLLh6/view?usp=drivesdk
  — ukuran Drive terverifikasi persis 156950499.
- Cert SHA-256 `f9cef686…aeb` identik v0.8.3 (apksigner dua APK) — overlay,
  save aman. Keystore permanen, password tidak ditampilkan/dicommit.
- Build errors=0, warnings=37 (MR_BUILD; shader Terrain/Lit unsupported dll),
  durasi Unity 18 menit 53 detik. Lisensi Personal sempat lepas (exit 198)
  dua kali, diaktifkan ulang gratis. Satu percobaan build terputus restart
  runtime, diulang dari cache.
- APK dikirim di chat, TIDAK ke GitHub (perintah Idin).

## Penerapan patch P10
- `midnight-rush-p10-FIX-lengkap_0_3u3d.zip` (468.718 byte, 257 file):
  G0–G9 save v6, editor stiker, telemetri, ukur performa, kenyamanan,
  pembuka karier, audit rilis, gerbang keputusan layanan, Rust mati default.
  288 tes lulus menurut user. Laporan patch dibaca
  (`docs/LAPORAN-PATCH-PENGEMBANGAN-10.md`): tidak ada file lama dihapus.
- `project/` ditimpa tanpa penghapusan aset. Baru `Scripts/Pengembangan10/`
  15 file .cs + `Resources/Pengembangan10/` 5 JSON + `Editor/MRAuditBuild.cs`.
  Berubah 10 file (Core, CarThumbnails, Game, BootstrapGerbangB, MRJelajah,
  MRSaveV2, BootstrapGerbangC, BootstrapGerbangEDamage/Modif, MRRaceCamera).
- Patch tidak berisi `UniversalRenderPipelineGlobalSettings.asset`;
  stripping dipertahankan (`m_StripUnusedVariants: 1`), ShaderKeeper jalan.
  `ArenaCikampek/` + `MRReal/` utuh. Backup:
  `backup-sebelum-pengembangan10/scripts-sebelum-p10.tar.gz`.
- Versi dinaikkan di `BuildSetup.cs` 0.8.3/32 → 0.9.0/33.

## UNLOCK SEMUA (perintah Idin: "buat jadi true semua yg ke lock wajib unlock
## ini tahap pengembangan")
1. `Resources/Pengembangan10/stiker.json`: `presetPartVonisHp` false → **true**
   (editor stiker terbuka).
2. `Resources/GerbangB/ekonomi-mobil.json`: `terbukaAwal` 8 mobil
   false → **true** (semua 9 mobil terbuka awal).
3. `Scripts/GerbangB/MRSaveV2.cs` Normalisasi: semua `unlockedCars` = true
   (save lama ikut terbuka) + `pembukaSelesai` = true (Blacklist langsung
   terbuka; popup tutorial pembuka tidak muncul).
4. `Resources/GerbangC/rivals.json` + `Resources/GerbangD/rivals-penuh.json`:
   `reqWins`/`reqBounty` semua 15 Raja → **0** (semua duel Raja terbuka).
5. `Scripts/GerbangD/MRKarierLanjut.cs`: `HeatTerbuka()` → **3**
   (Heat 2–3 + roadblock langsung terbuka).
Arena/mode tidak punya kunci di JSON/kode (sudah terbuka). Gameplay lain
tidak diubah. Unlock ini bisa dicabut sebelum rilis publik.

## Audio
- `Resources/Audio/` utuh 36 file, `MRAudioPack.cs` tidak ditimpa.
- Hook disambungkan ulang merge 3-arah (basis patch P9): Game.cs 21 titik,
  BootstrapGerbangB 1, MRJelajah 1. Satu konflik di Game.cs (nitro:
  `fxSrc.PlayOneShot` + `MRGetar.Getar(25)` P10 vs `MRAudioPack.NitroIgnite()`
  hook) diselesaikan mempertahankan NitroIgnite + Getar.
- Hook kejaran polisi tetap tersambung (MRKontrakKejaran 6 + MRPolisi 3
  referensi MRAudio di patch user).

Verdict HP menunggu Idin install: distrik E, endgame/ghost/cuaca P9,
stiker/kenyamanan/performa P10, unlock semua, audio.
