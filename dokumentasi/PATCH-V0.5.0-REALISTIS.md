# Midnight Rush v0.5.0 Realistis — Patch User

- Patch: `midnight-rush-v0.5.0-realistis__3__0_k9uu.zip` (10.786.411 byte, dari user).
- BASIS v0.4.2 (koreksi user): perubahan v0.5.0 hd-fix dibuang dari project — folder `Assets/MidnightRushHD` (+meta) dan `Tools/prepare_hd_assets.py` dihapus, tidak ada referensi MRHD tersisa di source. Patch hd-fix memang aditif, jadi file lama kembali persis keadaan v0.4.2, baru ditimpa patch realistis.
- Diterapkan: `project/Assets` dari zip (83 file: MRWorld GLB 5 arena `.glb.bytes` + layout + tekstur, shader MRPbr/MRPano/MRSkyUv, script Game/Car/Track dll). `BACA-DULU.md` dan `tools-blender/` tidak disalin ke proyek.
- `UniversalRenderPipelineGlobalSettings.asset` stripping mati (`m_StripUnusedVariants: 0`) TIDAK diterapkan; stripping proyek dipertahankan (`m_StripUnusedVariants: 1`).
- Versi 0.5.0 code 26, arm64 IL2CPP, GLES3, build errors=0 warnings=37 (MR_BUILD Succeeded).
- APK: `build/midnight-rush-v0.5.0-realistis.apk` — 91.801.706 byte (naik karena aset dunia MRWorld 18MB).
- Cert SHA-256 `f9cef686…aeb` identik v0.4.2 (apksigner terverifikasi) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: build pertama mati di tengah IL2CPP karena runtime restart; lisensi Unity Personal sempat lepas (exit 198), diaktifkan ulang gratis. Build ulang lewat `tools/unity-exec-proxy.sh` BuildSetup.BuildApk (SetupProject + ShaderKeeper.Run() di dalamnya) sukses 3 menit 22 detik. APK hd-fix lama tetap disimpan sebagai `build/midnight-rush-v0.5.0.apk` + `-hd-fix.apk`.
