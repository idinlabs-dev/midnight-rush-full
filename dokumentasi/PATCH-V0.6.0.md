# Midnight Rush v0.6.0 — Arena Cikampek → Purwakarta (Patch User)

- Patch: `midnight-rush-v0.6.0-cikampek-purwakarta-patch_0_nb4l.zip` (1.116.506 byte, dari user), basis v0.5.0 realistis.
- Diterapkan: isi `project/` dari zip ditimpa ke project utama (ProjectSettings hanya beda versi 0.6.0/code 27; script ArenaCikampekPurwakarta/ArenaCikampekRute/CikampekGeo/ArenaDefs/Game/Core/DayLookFix/QcBot, Editor BuildSetup/FlowTest, `Resources/ArenaCikampek/data/objek.bytes` + `penempatan.txt`, `Resources/UI/arena_cikampek.jpg`). `README.md`, `PASANG.md`, `data-osm/`, `tools/` tidak disalin ke proyek.
- Objek 3D ringan arena: patch membawa objek ter-bake di `objek.bytes` (yang dimuat kode, 198 dari 267 objek tampil). 6 GLB chunk + `katalog-penempatan.json` dari `arena-cikampek/objek3d/` juga dipasang ke `project/Assets/Resources/ArenaCikampek/` sesuai instruksi.
- Tidak ada `UniversalRenderPipelineGlobalSettings.asset` di patch; stripping proyek dipertahankan (`m_StripUnusedVariants: 1`).
- Versi 0.6.0 code 27, arm64 IL2CPP, GLES3, build errors=0 warnings=80 (MR_BUILD Succeeded, 9 menit 40 detik).
- APK: `build/midnight-rush-v0.6.0.apk` — 93.208.230 byte.
- Cert SHA-256 `f9cef686…aeb` identik v0.5.0 realistis (apksigner terverifikasi) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan ulang gratis (`license activate --personal`). Build lewat `tools/unity-exec-proxy.sh` BuildSetup.BuildApk (SetupProject + ShaderKeeper.Run() di dalamnya).
