# Midnight Rush v0.4.0 — Patch User

- Patch: `midnight-rush-v0.4.0-neon-fix_0_odw8.zip` (106.337 byte, dari user)
- Diterapkan 25 dari 26 file; `UniversalRenderPipelineGlobalSettings.asset` (stripping mati) TIDAK diterapkan, stripping proyek dipertahankan (`m_StripUnusedVariants: 1`).
- Versi 0.4.0 code 20, arm64 IL2CPP, GLES3, build errors=0.
- APK: `build/midnight-rush-v0.4.0.apk` — 74.455.356 byte.
- Cert SHA-256 `f9cef686…aeb` identik v0.3.11 (apksigner) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan ulang gratis. Percobaan pertama gagal Gradle plugin tidak terunduh (cache gradle default kosong); build ulang lewat `tools/unity-exec-proxy.sh` (GRADLE_USER_HOME karawang-game yang cache plugin-nya lengkap) sukses 2 menit 41 detik.
