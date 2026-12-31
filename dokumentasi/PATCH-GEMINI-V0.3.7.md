# Midnight Rush v0.3.7 — Patch Gemini Full PBR (termasuk v0.3.5 + v0.3.6)

- APK: `build/midnight-rush-v0.3.7.apk` — 74.654.250 byte, 0.3.7 code 13,
  arm64 IL2CPP, GLES3, build errors=0 (MR_BUILD Succeeded).
- Cert SHA-256 `f9cef686…aeb` identik v0.3.4 (apksigner terverifikasi) —
  overlay, save aman.
- Patch ditimpa 11 dari 12 file project/; `UniversalRenderPipelineGlobalSettings.asset`
  (stripping shader mati, m_StripUnusedVariants: 0) TIDAK diterapkan,
  stripping proyek dipertahankan (m_StripUnusedVariants: 1).
- ShaderKeeper.Run() jalan sekali lewat SetupProject di BuildApk.
- Tanpa QC sesuai perintah user: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan
  ulang gratis `license activate --personal --accept-eula`, lalu build sukses
  sekali jalan (5 menit 42 detik) tanpa masalah Gradle.
