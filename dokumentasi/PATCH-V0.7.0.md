# Midnight Rush v0.7.0 — Arena Cikampek → Purwakarta Final (Patch User) + Audio

- Patch: `midnight-rush-v0.7.0-cikampek-purwakarta-fix_0_auw8.zip` (26 MB, dari user), basis v0.6.0.
- Diterapkan: isi `midnight-rush-source/project/` ditimpa ke project utama. Folder assets yang dikosongkan di source (Models/MRWorld/Tex/Textures/UI, hanya file penanda KOSONG) TIDAK menimpa assets asli project. `Assets/Resources/ArenaCikampek/` dimirror persis patch (Tex/World baru, aset arena lama v0.6.0 dibuang). README/data-osm/tools tidak disalin ke proyek.
- `UniversalRenderPipelineGlobalSettings.asset` dari patch TIDAK diterapkan; file proyek dipertahankan, stripping tetap hidup (`m_StripUnusedVariants: 1`). ShaderKeeper.Run() jalan lewat SetupProject di BuildApk.
- Audio user terpasang 36 file ke `project/Assets/Resources/Audio/`: sound pack 26 WAV (UI 5, Race 6, Vehicle 10, Police 5) + README-AUDIO.md + 9 MP3 narator di `Audio/suara/`. Patch belum punya pemutarnya, jadi ditambah wiring minimal `Assets/Scripts/MRAudioPack.cs`: intro narator "Midnight Rush by Idin Iskandar" diputar sekali saat game mulai + API `MRAudioPack.Play(path)` untuk klip lain. Gameplay user tidak diubah.
- Versi 0.7.0 code 28, arm64 IL2CPP, GLES3, build errors=0 warnings=81 (MR_BUILD Succeeded, 23 menit 5 detik).
- APK: `build/midnight-rush-v0.7.0.apk` — 141.088.743 byte.
- Cert SHA-256 `f9cef686…aeb` identik v0.6.0 (apksigner terverifikasi) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan ulang gratis (`license activate --personal --accept-eula`). Build lewat `tools/unity-exec-proxy.sh` BuildSetup.BuildApk.
- Belum diupload Drive (parent yang upload).
