# Midnight Rush v0.5.0 — Patch User (HD Realism Fix)

- Patch: `midnight-rush-v0.5.0-hd-fix_1_8ldd.zip` (40K, dari user), basis v0.4.2.
- Diterapkan: seluruh `project/` dari zip (17 file `Assets/MidnightRushHD/` — Editor setup/audit/migration, Scripts WheelCollider/AI/race/camera/HUD/progression, shader `MRWetAsphalt`, plus `Tools/prepare_hd_assets.py`). Tidak ada file `UniversalRenderPipelineGlobalSettings.asset` di patch ini, stripping proyek tidak disentuh. `PASANG-DAN-CHANGELOG.md`/`RELEASE-MANIFEST.json`/`DOWNLOAD-INFO.txt` tidak disalin ke proyek.
- Catatan jujur: patch ini aditif — script HD baru belum terpasang ke scene/gameplay lama; changelog-nya sendiri minta langkah manual di Editor (menu Midnight Rush > HD > Apply URP Project Settings, Configure Open Scene, migrasi kendaraan, profil PBR). Build ini menimpa source + menaikkan versi, tanpa langkah manual itu.
- Perbaikan compile minimal (penyebab build saja, 3 titik):
  1. `MRHDMaterialProfile.cs:14` — `[Tooltip="...")]` → `[Tooltip("...")]` (kurung buka hilang).
  2. `MRHDChaseCamera.cs` — `target.TransformPoint(...)` → `target.transform.TransformPoint(...)` (4 titik).
  3. `MRHDProjectSetup.cs:23` — `ShadowResolution.High` → `UnityEngine.ShadowResolution.High` (ambiguitas namespace URP).
- Versi 0.5.0 code 25, arm64 IL2CPP, GLES3, build errors=0 (MR_BUILD Succeeded, warnings=21).
- APK: `build/midnight-rush-v0.5.0.apk` — 74.611.054 byte.
- Cert SHA-256 `f9cef686…aeb` identik v0.4.2 (apksigner terverifikasi) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan ulang gratis (`unity license activate --personal --accept-eula`). Build pertama OOM-killed saat compile shader karena build Unity proyek lain jalan bersamaan; build ulang lewat `tools/unity-exec-proxy.sh` BuildSetup.BuildApk (SetupProject + ShaderKeeper.Run() di dalamnya) sukses.
