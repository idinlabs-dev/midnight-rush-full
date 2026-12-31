# Midnight Rush v0.3.9 — Patch User

- Patch: `midnight-rush-v0.3.9-sesuai-ekspektasi-patch_0_41yy.zip` (84.506 byte, dari user sendiri)
- Diterapkan 14 dari 15 file; `UniversalRenderPipelineGlobalSettings.asset` (stripping mati) TIDAK diterapkan, stripping proyek dipertahankan.
- Versi 0.3.9 code 15, arm64 IL2CPP, GLES3, build errors=0.
- APK: `build/midnight-rush-v0.3.9.apk` — 74.650.878 byte.
- Cert SHA-256 `f9cef686…aeb` identik v0.3.7 (apksigner) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan ulang gratis. Gradle gagal unduh plugin (sertifikat egress dl.google.com + maven central) — diatasi cermin lokal google-maven (18099) + maven-central (18100) via settingsTemplate sementara; template + init script sudah dicabut setelah build, ProjectSettings dikembalikan useCustomGradleSettingsTemplate: 0.
