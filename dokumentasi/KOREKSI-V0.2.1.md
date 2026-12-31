# Midnight Rush v0.2.1 — Koreksi Grafik Lovable + Kamera Medium/Kokpit

Tanggal: 29 Des 2026. APK: `build/midnight-rush-v0.2.1.apk`
**62.849.098 byte**, `com.idin.midnightrush`, versionName 0.2.1, versionCode 4,
arm64-v8a, IL2CPP, ASTC. Sertifikat SHA-256
`f9cef686ac4ee452b809c86aaeb9b0135a980f7ecd126510c12f52cb92b67aeb`
— **identik v0.2.0**, menimpa tanpa uninstall, save tetap.
Build `MR_BUILD result=Succeeded errors=0`.

Sumber: koreksi grafik Lovable `koreksi-v021/` (dari 3 screenshot HP v0.2.0)
+ source kamera Lovable `kamera-lovable/` (diminta user "biar sekalian",
diintegrasikan ke build yang sama karena v0.2.1 belum final).

## Per masalah screenshot v0.2.0 → yang terpasang

| Masalah di HP | Koreksi terpasang |
|---|---|
| Mobil siluet hitam pekat | metallic cat 0.75→**0.5** (0.25 cat terang), luminans min 0.14, cubemap lingkungan neon prosedural 64px + ambient Trilight, reflection intensity 1.15/1.0, probe realtime hanya tier Tinggi (skybox 1.25, tiap 3 frame), lampu depan emisi 4.0, belakang 2.2/rem ×2.5, velg 0.32, glow kolong elips cyan alpha 0.35 maks 1.2 (`SoftGroundGlow`) |
| Trapesium putih-cyan menyilaukan | shader puddle baru: elips lembut (`_Shape=1`, `_EdgeSoft`, fresnel, riak, `_MaxBright=1.8`), kolam 5.2×14→**4.2×9 m alpha 0.22**, quad tanah mobil dibuang dari cermin showroom |
| Latar showroom hitam bintik | strip 2.2, neon 2.0–2.8, softbox, haze, skyline 1.35, key/rim/fill 26/38/7, kamera 5.4/FOV33/pitch8, framing menu +11°/garasi −12° (`SetFraming`) |
| Jendela gedung meledak putih | emisi fasad 1.25→**0.55**, billboard 0.75, neon vertikal 1.2/horizontal 1.5, exposure balap **0**/showroom **+0.25**, contrast 14→**6**, bloom threshold **1.1/1.2**, intensity 0.45–0.6, scatter 0.55, clamp 16, split toning dilemahkan, LiftGammaGain angkat hitam |
| Aspal hitam | smoothness aspal **0.8** (mask menghormati parameter), marka 0.8, kepala lampu (2.6,2.2,1.5), halo alpha 0.30, bulan 0.7, barrier emisi 1.3/1.7 |
| Teks papan neon terbalik cermin | UV `MeshBuilder.Card()` dibalik; chevron `legacyUV:true` |
| Speedometer kepotong bawah | `HudLayoutFix` baru: referensi 1920×1080 match-height, speedometer bawah-tengah y66 font104, KM/JAM y26, bar nitro y196, safe area |
| Tombol NITRO/GAS/REM kotak raksasa | tombol **bulat**: GAS Ø230, NITRO Ø150 di atas GAS, REM Ø160, kiri/kanan 190, sentuh +24px |

Wiring dokumen: `Skybox/Cubemap` masuk Always Included Shaders, URP lights
Per Pixel + Per Object Limit **3** (`MR_LIGHTS main=1 add=1 limit=3`),
ShaderKeeper.Run() ulang (`MR_SHADERKEEP_OK`).

## Kamera Medium/Kokpit (baru di build ini)

- 9 file `kamera-lovable/` → `Assets/Scripts/Camera/` (namespace
  `MidnightRush.CameraSystem`): CameraRig, ChaseCamMode (medium 5,0 m/1,65 m,
  FOV 54°), CockpitCamMode (POV mata kiri FOV 58°, near 0.03), CockpitBuilder
  (dashboard/setir D-shape/spion prosedural), CockpitGauges (km/j, gigi, bar
  RPM, LED shift), DriverArms + LimbMeshBuilder (lengan jaket balap +
  sarung tangan, IK dua tulang, grip 9:15, hand-slide, countersteer drift),
  CockpitTextures, CameraSwitchButton.
- Tombol ganti kamera HUD kanan atas (Ø110, sentuh 134) via
  `HudLayoutFix.AddCameraButton`; tombol pause digeser ke kiri tombol kamera.
- Transisi 0,35 dtk; FOV nitro milik CameraRig (Medium +9°, Kokpit +5°),
  `GraphicsSetup.SetSpeedFx` hanya vignette/chroma/motion blur — tidak dobel.
  Kamera kejar lama di Game.cs dihapus; Bootstrap hanya kirim telemetry
  (steer/speed/nitro/slip/drift) tiap frame.
- Pilihan tersimpan: `SaveData.cameraMode` (0 Medium/1 Kokpit) di save JSON
  resmi + PlayerPrefs `mr_cam_mode`; default Medium. Rig dibuat saat balap
  mulai, `Dispose` saat keluar menu/hasil (bodi kembali dari ShadowsOnly).
- Interior/lengan prosedural = placeholder orisinal (belum ada aset GLB
  kokpit/lengan); loader `Resources/Models/Cockpit/...` siap bila aset ada.

## Adaptasi integrasi (kode Lovable belum pernah di-compile)

Grafik:
- Track koreksi berbasis versi sebelum chunking → chunking 120 m v0.2.0
  dipertahankan, nilai koreksi diterapkan ke Track backup v0.2.0.
- GraphicsSetup: `BloomActive`/`PostExposure`/`BloomThreshold` untuk assert,
  refresh bloom/motion blur saat ganti tier, guard DontDestroyOnLoad.
- ShowroomStage: `Rig` + `Create(..., livery)` memakai CarRig hero (decal +
  cat live), cermin dari renderer rig, `ApplyRoomSettings()` (toggle, bukan
  Destroy); kamera showroom dikendalikan `ShowroomStage.LateUpdate`.
- CarMaterials: pemetaan nama GLB asli digabung (Paint 2 aksen grafit, Carbon
  bertekstur, Signallight HDR diturunkan, ExhaustDark asli, Mirror chrome);
  log MR_CARMATS membuktikan pemetaan.
- Core Res.LitMat: mask smoothness menghormati parameter (dulu dipaksa 1).
- Game: HudLayoutFix.Apply + SetColors tombol, `stage.SetFraming(garage)`,
  probe hanya tier Tinggi (dibuat ulang bila naik tier), IntervalFrames=3.
- BuildSetup: versi 0.2.1 code 4, Skybox/Cubemap Always Included,
  `EnsureUrpLights()` Per Pixel + limit ≥3 via SerializedObject.

Kamera:
- `SaveAdapter` diarahkan ke `GameSave.Data.cameraMode` + `GameSave.Store()`
  (asumsi Lovable `SaveData.Current/Write()` tidak ada di proyek).
- `CameraSwitchButton`: `iconImage` diakses dari method static → diperbaiki
  ke `owner.iconImage` (error CS0120 ×4, satu-satunya error compile kamera).
- Telemetry resmi dari CarPhysics (bukan refleksi); Gear=0 → fallback rig.
- Assert metallic FlowTest menerima 0.5 (gelap)/0.25 (terang) sesuai aturan
  Lovable — cat hasil ganti di garasi terang sehingga 0.25 yang benar.

## Bukti uji

- SetupProject EXIT=0: MR_SIGNING custom keystore, MR_INPUT_HANDLER Both,
  MR_SHADER_KEPT Skybox/Cubemap, MR_SHADERKEEP_OK, MR_LIGHTS main=1 add=1
  limit=3, MR_SETUP_OK version=0.2.1 code=4.
- **FlowTest FLOW_ALL_OK — 52 PASS**: alur menu→balap (gas 0→142 km/jam),
  garasi ganti cat, BALAP SEKARANG, 5 shader + Skybox/Cubemap, tier Tinggi
  bloom, cat Complex Lit, probe, stage, chunk 235/240, exposure 0 + threshold
  1.1, metallic 0.25 terang, emisi fasad 0.55, kolam elips _Shape=1
  _MaxBright=1.8, UV Card dibalik + chevron legacy, speedometer safe area
  y=66, tombol GAS/NITRO/REM bulat 230/150/160, **CameraRig terbuat, mode
  awal = save, kokpit aktif hanya di mode kokpit, toggle Medium↔Cockpit +
  pilihan tersimpan (save JSON + PlayerPrefs), root kokpit aktif setelah
  toggle**.
- **SimTest SIM_ALL_OK**: trek 1312.2 m/524 sampel, akselerasi 197 km/jam/12
  dtk, belok 54°, drift skor 68, nitro 184.4→280.8, AI 2 lap 64.4 dtk,
  autopilot 1 lap 33.0 dtk, save round-trip ok (termasuk cameraMode).
- APK: manifest package/version/arm64 terverifikasi aapt2; sertifikat sama
  v0.2.0; shader di dalam APK terverifikasi dari isi file: URP Lit, URP
  Unlit, URP Complex Lit, MidnightRush/NeonFx, MidnightRush/
  NeonPuddleReflection, Skybox/Cubemap.
- Backup file v0.2.0 di `backup-v0.2.0/`.
- Catatan build: 4 percobaan awal gagal di unduhan plugin Gradle (proxy
  MITM: truststore JDK Unity tidak memuat CA egress + cache negatif daemon).
  Diperbaiki via `~/.gradle/gradle.properties` (proxy) + truststore berisi CA
  egress; dependensi kini ter-cache di `/root/.gradle`.

## Minus jujur (belum tes HP)

- **Belum diuji di HP fisik**: tampilan akhir koreksi (mobil tidak hitam lagi?
  trapesium hilang? jendela tidak meledak?), FPS, dan rasa kamera
  Medium/Kokpit belum terbukti. Vonis HP + rekam video untuk dinilai ulang
  Lovable mode Chat (naik dari 3–4/10?).
- Kokpit/lengan prosedural placeholder: bentuk setir/tangan/jaket belum
  setara aset GLB HD; posisi mata/setir mungkin perlu geser setelah lihat HP.
- Spion hidup hanya tier Tinggi (256×96 @15Hz); biaya GPU kokpit belum
  diukur profiler.
- UI belum pakai font baru (dari v0.2.0, belum dikerjakan).
