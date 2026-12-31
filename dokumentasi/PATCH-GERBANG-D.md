# Patch Gerbang D — v0.8.3

Build-only oleh Muse, tanpa QC, 31 Des 2026.

- APK: `build/midnight-rush-v0.8.3.apk` — **156.669.243 byte**, versi **0.8.3
  code 32** (aapt2 terverifikasi; patch tidak menyebut versi, dinaikkan dari
  0.8.2/31 agar bisa menimpa), arm64 IL2CPP, GLES3, ASTC.
- Cert SHA-256 `f9cef686…aeb` identik v0.8.2 (apksigner, dua APK
  dibandingkan) — overlay, save aman.
- Build errors=0, warning CS 194 baris (176 CS0618 obsolete API, 12 CS0414,
  4 CS0108, 2 CS0219), durasi Unity ±10 menit. Lisensi Personal sempat lepas
  (exit 198), diaktifkan ulang gratis via Unity CLI
  (`license activate --personal --accept-eula`).
- Belum diupload Drive (parent yang upload + verifikasi byte).

## Penerapan patch
- `midnight-rush-gerbang-d-fix_0_kqd0.zip` (303.458 byte, 149 file):
  `project/` ditimpa tanpa penghapusan aset. File berubah persis laporan
  patch (`docs/LAPORAN-PATCH-GERBANG-D.md`): `Game.cs`,
  `GerbangB/BootstrapGerbangB.cs`, `GerbangB/MRJelajah.cs`, `GerbangC/`
  (`BootstrapGerbangC`, `MRKontrakKejaran`, `MRPolisi`, `MRPolisiGerak`,
  `MRBounty`, `MRRaja`), `Resources/GerbangC/kontrak-kejaran.json`; baru
  `Scripts/GerbangD/` 11 file + `Resources/GerbangD/` 6 JSON.
- **File lama dihapus sebelum patch dipasang** sesuai perintah user/laporan:
  `Scripts/GerbangC/MRBlacklist.cs` + `.meta`. Tiga stub lama lain
  (`MRRoadblock.cs`, `MRSprint.cs`, `MRTimeTrial.cs`) ternyata tidak pernah
  ada di project utama (stub Gerbang D belum pernah diterapkan; project
  langsung dari Gerbang C), jadi tidak ada yang dihapus untuk ketiganya.
  Terverifikasi tidak ada kelas ganda `MRBlacklist/MRRoadblock/MRSprint/
  MRTimeTrial` tersisa.
- Patch tidak berisi `UniversalRenderPipelineGlobalSettings.asset`;
  stripping dipertahankan (`m_StripUnusedVariants: 1`), ShaderKeeper jalan
  via SetupProject. `ArenaCikampek/` + `MRReal/` utuh (tidak ada di patch).
  Manifest + ProjectVersion patch identik project.
- Versi dinaikkan di `BuildSetup.cs` (AppVersion 0.8.3, code 32).

## Audio
- `Resources/Audio/` utuh 36 file, `MRAudioPack.cs` tidak ditimpa patch.
- Hook v0.8.2 disambungkan ulang via merge 3-arah (basis patch Gerbang C →
  hook → patch Gerbang D), **tanpa konflik**: `Game.cs` 21 titik,
  `BootstrapGerbangB.cs` 1 (rival sting), `MRJelajah.cs` 1 (nitro).
- Hook kejaran polisi tetap tersambung: `MRAudioKejaran.Sirine/Terdeteksi/
  Lolos/Tertangkap` diisi di `MRAudioPack.Awake` (sirine loop, heat_up +
  narator dikepung, evaded + bounty_gain, busted sting). Gameplay tidak
  diubah.

## Isi patch menurut user/laporannya
D1 Heat 2–3 eskalasi (terbuka setelah Raja #15 dan #13 tumbang, bounty
x1,5/x2); D2 polisi agresif side-swipe + interceptor memblok jalur tetap
bercelah; D3 roadblock bercelah, diterobos ≥22 m/s, bounty 600 sekali;
D4 15 Raja duel berurutan AI makin sulit + gaya/dialog; D5 Blacklist 15
kartu bisa digeser, Raja jauh siluet; D6 Sprint A–B 3 km Kota Neon lawan
3 AI; D7 Time Trial 6 checkpoint Jalan Tol bonus terbatas; D8 livery +
stripe per Raja; D9 progres karier save v3 tanpa migrasi. Rust tidak
dipakai (tetap C#, `MRPolisiRustFfi.cs` nonaktif). Tes user: 93 lulus
headless.

Verdict HP (Heat 2–3, roadblock, sprint/time trial, audio) menunggu user
install.
