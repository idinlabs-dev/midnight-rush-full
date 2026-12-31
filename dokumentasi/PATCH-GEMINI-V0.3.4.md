# Midnight Rush v0.3.4 — Patch Gemini Genshin HD (termasuk fix ghosting v0.3.3)

- APK: `build/midnight-rush-v0.3.4.apk` — 74.653.990 byte, 0.3.4 code 10, arm64 IL2CPP, GLES3, errors=0.
- Cert SHA-256 `f9cef686…aeb` identik v0.3.2 (apksigner) — overlay, save aman.
- Patch ditimpa 9 dari 10 file; `UniversalRenderPipelineGlobalSettings.asset`
  (stripping shader mati) TIDAK diterapkan, stripping proyek dipertahankan.
- Tanpa QC sesuai perintah user: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lisensi Unity Personal diaktifkan ulang; Gradle plugin
  `com.android.application:9.1.1` gagal unduh langsung (sertifikat egress
  dl.google.com) — diatasi cermin lokal `tools/google-maven-mirror.py` +
  init script sementara (sudah dicabut) + proxy gradle.properties disegarkan
  dalam proses yang sama. Cache Gradle di `/root/.gradle`
  (GRADLE_USER_HOME=/root/.gradle).
