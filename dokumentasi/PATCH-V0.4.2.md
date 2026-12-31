# Midnight Rush v0.4.2 — Patch User

- Patch: `midnight-rush-v0.4.2-fix_0_0vm0.zip` (121.298 byte, dari user)
- Diterapkan 28 dari 30 file; `UniversalRenderPipelineGlobalSettings.asset` (stripping mati, `m_StripUnusedVariants: 0`) TIDAK diterapkan, stripping proyek dipertahankan (`m_StripUnusedVariants: 1`). `PASANG-DAN-CHANGELOG.md` tidak disalin ke proyek.
- Versi 0.4.2 code 22, arm64 IL2CPP, GLES3, build errors=0 (MR_BUILD Succeeded).
- APK: `build/midnight-rush-v0.4.2.apk` — 74.526.466 byte.
- Cert SHA-256 `f9cef686…aeb` identik v0.4.1 (apksigner terverifikasi) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lewat `tools/unity-exec-proxy.sh` BuildSetup.BuildApk (SetupProject + ShaderKeeper.Run() di dalamnya), keystore permanen yang sama, sukses sekali jalan.
