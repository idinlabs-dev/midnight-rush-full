# Patch Gerbang C — v0.8.2

Build-only oleh Muse, tanpa QC, 31 Des 2026.

- APK: `build/midnight-rush-v0.8.2.apk` — **156.642.239 byte**, versi **0.8.2
  code 31** (aapt2 terverifikasi; patch tidak menyebut versi, dinaikkan dari
  0.8.1/30 agar bisa menimpa), arm64 IL2CPP, GLES3, ASTC.
- Cert SHA-256 `f9cef686…aeb` identik v0.8.1 (apksigner, dua APK
  dibandingkan) — overlay, save aman.
- Build errors=0, warning CS unik 55 baris (mayoritas CS0618 obsolete API),
  durasi Unity ±8 menit (inkremental). Lisensi tidak lepas kali ini.
- Belum diupload Drive (parent yang upload + verifikasi byte).

## Penerapan patch
- `midnight-rush-gerbang-c-fix_0_q352.zip` (266.908 byte, 127 file):
  `project/` ditimpa tanpa penghapusan. File berubah persis laporan patch:
  `Game.cs`, `GerbangB/BootstrapGerbangB.cs`, `MRJelajah.cs`, `MRBengkel.cs`,
  `MRSaveV2.cs`, `MRTraffic.cs`, `Resources/GerbangC/heat1.json`; baru
  `Scripts/GerbangC/` 11 file (9 stub C1–C9 terisi +
  `BootstrapGerbangC.cs` + `MRPolisiGerak.cs`).
- Patch tidak berisi `UniversalRenderPipelineGlobalSettings.asset`;
  stripping dipertahankan (`m_StripUnusedVariants: 1`), ShaderKeeper jalan
  via SetupProject. `ArenaCikampek/` + `MRReal/` utuh (tidak ada di patch).
- Versi dinaikkan di `BuildSetup.cs` (AppVersion 0.8.2, code 31).

## Audio
- `Resources/Audio/` utuh 36 file, `MRAudioPack.cs` tidak ditimpa patch.
- Hook v0.8.1 disambungkan ulang via merge 3-arah (basis arena-fix →
  hook → patch Gerbang C): `Game.cs` 21 titik, `BootstrapGerbangB.cs` 1
  (rival sting), `MRJelajah.cs` 1 (nitro). Satu konflik merge di
  `ResumeRace()` diselesaikan manual: `kontrak.JedaSuara(false)` +
  `MRAudioPack.SetRacePaused(false)` dua-duanya dipertahankan.
- Polisi sekarang tersambung (hook `MRAudioKejaran` user diisi di
  `MRAudioPack.Awake`, gameplay tidak diubah):
  - `Sirine` → loop `police_siren_loop` on/off murni (tanpa narator,
    aman untuk pause/resume `JedaSuara`).
  - `Terdeteksi` → `heat_up_alert` + narator "Anda dikepung polisi".
  - `Lolos` → sirine mati + `evaded_chime` + `bounty_gain`.
  - `Tertangkap` → `RaceStop` + `busted_sting`.
  - Nada sirine prosedural cadangan user tidak lagi dipakai.

## Isi patch menurut user/laporannya
C1 bengkel tertutup selama kejaran (bukan lolos instan); C2 state machine
Aman→Terdeteksi→Dikejar→Lepas deteksi→Lolos/Tertangkap + bar BUSTED;
C3 polisi Heat 1, 1–2 unit memepet, lampu merah-biru, ikut putar balik;
C4 bounty sesi→karier, koin terpisah, denda maks 800, anti klaim ganda;
C5 duel Raja #15 Raka "ASPAL BASAH" (syarat 2 menang + 5.000 bounty,
hadiah 15.000 koin); C6 kontrak kejaran bertahan 60 detik lalu lolos;
C7 HUD kejaran (Heat, bounty sesi, status, cooldown, bar BUSTED);
C8 papan Blacklist awal (kartu #15 + slot #14 terkunci); C9 save v3
migrasi v2 tanpa membuka mobil terkunci. Tes user: 53 lulus headless.

Verdict HP (kejaran, polisi, audio sirine/narator) menunggu user install.
