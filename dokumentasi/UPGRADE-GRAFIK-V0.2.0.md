# Midnight Rush v0.2.0 — Upgrade Grafik Lovable Terpasang

Tanggal: 29 Des 2026. Perintah Idin: "Gas terapkan upgrade grafik Lovable ke v0.2.0".
Sumber: `audit-lovable/` (audit + 7 C# + 2 shader dari Lovable, mode Chat). Kode Lovable
diintegrasikan apa adanya; penyesuaian integrasi dicatat per poin di bawah. Backup v0.1.1
di `backup-v0.1.1/`.

## APK

- `build/midnight-rush-v0.2.0.apk` — **62.690.090 byte** (v0.1.1: 51.569.005; naik karena
  varian shader Complex Lit + keeper material + flake normal).
- `com.idin.midnightrush`, versionName **0.2.0**, versionCode **3**, label "Midnight Rush",
  native-code arm64-v8a, screenOrientation=11 (sensorLandscape), IL2CPP, ASTC.
- Signing keystore permanen yang sama; sertifikat SHA-256
  `f9cef686ac4ee452b809c86aaeb9b0135a980f7ecd126510c12f52cb92b67aeb` — **identik v0.1.1**
  (diverifikasi apksigner dua APK), jadi menimpa tanpa uninstall, save tetap.
- Build: `MR_BUILD result=Succeeded errors=0 warnings=29`.

## Per poin audit

### 1. ShaderKeeper + keyword + fog — TERPASANG
- `ShaderKeeper.cs` → `Assets/Editor/`, dipanggil dari `BuildSetup.SetupProject()`.
  Membuat 17 keeper material di `Assets/Resources/ShaderKeep/` (8 kombinasi keyword Lit,
  cat hero/AI, kaca, ban, velg, emisi, transparan premultiplied, NeonFx, NeonPuddle) +
  flake normal `Resources/Textures/car_flake_n.png`. Fog stripping = Custom + Exp2 kept
  (terverifikasi `m_FogStripping: 1` di GraphicsSettings).
- Always Included Shaders v0.1.1 dipertahankan + ditambah Complex Lit, NeonFx,
  NeonPuddleReflection (`MR_SHADER_KEPT` ×3 di log setup).
- **Bug lama ditemukan & diperbaiki:** `Res.LitMat` v0.1.1 salah eja keyword
  `_METALLICGLOSSMAP` (nama Standard, tak dikenal URP) → mask aspal tak pernah aktif,
  aspal tampil metallic=1/smoothness=1 polos. Sekarang `_METALLICSPECGLOSSMAP`.
  `FxMat` juga kini `_SURFACE_TYPE_TRANSPARENT` + RenderType Transparent.
- Fog scene disetel setelah NewScene di SetupProject (sebelum SaveScene).
- Bukti di APK: kelima shader (Lit, Unlit, Complex Lit, NeonFx, NeonPuddleReflection)
  ditemukan di `assets/bin/Data/globalgamemanagers` hasil unzip APK.

### 2. GraphicsSetup HDR/bloom/ACES/grading/vignette — TERPASANG
- `QualityApplier` lama diganti jembatan ke `GraphicsSetup` (save 0/1/2 → Low/Mid/High,
  tetap tersimpan). Render scale 0.7/0.8/0.9, bloom threshold 0.95, ACES, exposure +0.3,
  kontras/saturasi/white-balance/split-toning/vignette, motion blur + chroma hanya tier
  Tinggi lewat `SetSpeedFx(nitroSmooth, speed01)` tiap frame balap.
- Penyesuaian: `UpdateTierFx()` ditambah — Volume dibangun sekali, tapi ganti kualitas di
  Pengaturan harus mengubah bloom/motion blur saat itu juga. `BloomActive` untuk assert.
  `DontDestroyOnLoad` dijaga `Application.isPlaying` (melempar exception di edit mode).
- FSR 1: API runtime `upscalingFilter` obsolete di 6000.7 tanpa setter publik; yang
  berlaku daftar prioritas upscaler di aset URP. `BuildSetup.EnsureFsrUpscaler()` menyetel
  `amd.fsr1` prioritas pertama di Mobile_RPAsset (`MR_FSR` di log). Panggilan obsolete
  Lovable dipertahankan (warning saja).
- Deskripsi kualitas di Pengaturan diperbarui sesuai isi tier.

### 3. CarReflectionProbe — TERPASANG
Mengikuti mobil pemain, layer mobil (8) dikecualikan, interval per tier (Tinggi 2 frame,
Sedang 6, Rendah mati), hanya aktif di layar Balap/Hasil, target diganti tiap StartRace.

### 4. CarMaterials clearcoat+flake — TERPASANG
- Mobil pemain + showroom = hero (Complex Lit clearcoat + flake normal), AI = Lit murah.
- `Kind()` dicocokkan ke nama material GLB asli: `Paint 2 …` tetap aksen grafit dua-tone
  (bukan cat utama), `Tireside/Tiretread` ban, `Rim1/Rim2` velg, `Brakelight` lampu
  belakang (kaliper `Brake` tidak ikut), `ChromeExhaust` krom (`ExhaustDark` tetap
  gelap), `Mirror`→krom, `Carbon` material karbon bertekstur, `Signallight` emisi amber
  HDR. Kaca premultiplied, ban 0.045, velg metalik, lampu HDR (depan ~7, belakang idle
  3.2 ×3.2 saat rem via `SetBrake` — pemain dari input rem, AI saat melambat).
- Ganti cat/livery live tetap jalan (garasi + balap): `SetPaint` delegasi ke `CarLook`,
  decal livery dibangun setelah material. FlowTest: paintIndex 1→2 lolos.
- Assert FlowTest: shader cat pemain = `Universal Render Pipeline/Complex Lit`.

### 5. ShowroomStage 3D — TERPASANG
Ruang showroom sungguhan di Menu/Pilih Mobil/Garasi: turntable berputar, lantai basah
semi-transparan + mobil cermin di bawahnya, strip neon cyan/magenta, rim light, probe
ruangan. Penyesuaian: kamera tetap dikendalikan Bootstrap (`DriveCamera=false`) karena
posisi panel beda per layar (menu panel kiri/mobil kanan; Mobil/Garasi panel kanan/mobil
kiri); mobil showroom dibuat lewat `CarRig` hero supaya decal livery + ganti cat live
terlihat, cermin = salinan rig tanpa CarRig/CarFx/partikel/lampu, material bersama jadi
ikut berubah warna. Ambient/fog showroom vs balap dipisah (`ApplyRoomSettings` /
`TrackBuilder.ApplyRaceSettings`) supaya fog showroom tidak bocor ke balap. Panel
eksklusif v0.1.1 utuh (FlowTest panel tunggal di semua layar lolos). Gambar latar
  `menu_bg` opak di Menu dibuang (sebelumnya menutupi mobil 3D), `SetSpeedFx(0,0)`
  di `Show()` agar chroma nitro tidak bocor ke menu, `realtimeReflectionProbes=true`.

### 6. Aspal basah + NeonPuddleReflection — TERPASANG
- Alpha `asphalt_mask.png` di-remap 111–209 → **89–242** (smoothness ±0.35 kering –
  ±0.95 genangan; asli di backup). Dengan perbaikan keyword poin 1, mask ini sekarang
  benar-benar aktif di HP.
- Streak pantulan cyan/magenta/hangat + kolam cahaya lampu jalan memakai shader
  `MidnightRush/NeonPuddleReflection` (riak + fresnel + kedip), `_Tint` HDR ≈ warna lama
  ×2, queue 2990, fallback `FxMat` bila shader null. Kepala lampu jalan emisi dinaikkan
  ke (6, 5, 3.5) untuk bloom; emisi fasad gedung bervariasi per fasad.
- Catatan tuning: kontribusi akhir streak = tekstur × tint (rgb dan alpha), jadi ×2 di
  keduanya ≈ ×4 terang sebelum fresnel — perlu dicek mata di HP, mungkin perlu diturunkan.

### 7. ChunkedMeshBuilder per 120 m — TERPASANG
Aspal, marka, trotoar, pembatas, fasad gedung, papan neon/billboard, tiang/kepala/halo/
kolam lampu, streak, chevron dipotong per chunk 120 m. Checker start, gantry, tanah kota,
skyline tetap satu mesh (satu lokasi / tak bisa di-cull per-s). Gameplay tidak tersentuh:
collision/AI analitik spline, tidak ada mesh collider. Hasil FlowTest: **240 mesh trek,
235 di antaranya chunk** — frustum culling sekarang membuang mayoritas; material sama per
chunk jadi SRP Batcher tetap jalan. Risiko: draw call naik bila kamera melihat jauh;
belum terukur FPS-nya di HP.

### 8. CarFx partikel — TERPASANG
Asap ban kiri/kanan, semprotan air jalan basah, percikan tabrakan (dari kontak dinding/AI,
arah normal + kekuatan benturan), api nitro biru + lampu titik di tier Tinggi. Slip dihitung
dari kecepatan lateral asli. Laju asap/semprot dikali `QualityApplier.ParticleScale`
mengikuti pengaturan pemain. Fallback shader Unlit bila NeonFx null (anti pola bug v0.1.0).

### 9. HUD/UI — SEBAGIAN
Terpasang: tombol kartu arena/swatch cat/kartu livery tidak lagi berubah biru royal saat
ditekan (warna tekan magenta/cyan); label "SEGERA" → **TERKUNCI** + syarat level
(arena Lv 15/20/25, kelas mobil Lv 15–35); stat bar Pilih Mobil jadi **10 segmen + angka**
(312 km/j, 3,9 dtk, 8,0, 7,4).
Tidak dikerjakan: font baru (dilewati — tidak ada unduhan font OFL yang diverifikasi
lisensinya di sesi ini), tombol miring gradien, transisi geser/fade antar layar,
speedometer busur + gigi, countdown punch/flash, siluet mobil terkunci. Itu rombakan UI
tersendiri, bukan sekadar wiring.

## Bukti uji

- Compile bersih: SetupProject exit 0, errors=0 (warning obsolete saja).
  `MR_SHADERKEEP_OK`, `MR_FSR`, `MR_SETUP_OK version=0.2.0 code=3`.
- FlowTest **FLOW_ALL_OK** — 24 assert v0.1.1 (menu→Pilih Mobil→GUNAKAN MOBIL→Countdown,
  gas 0→142 km/jam, garasi ganti cat, BALAP SEKARANG) + 11 assert baru v0.2.0 (5 shader
  ada, tier Tinggi bloom/volume aktif, cat Complex Lit, CarFx, probe, ShowroomStage,
  chunk 235/240).
- SimTest **SIM_ALL_OK** — angka sama persis v0.1.1 (akselerasi 197 km/jam/12 dtk, drift
  skor 68, nitro 184→281, AI 2 lap 64,4 dtk, autopilot 1 lap 33,0 dtk, save round-trip).
- Manifest + sertifikat diverifikasi aapt2/apksigner (di atas); shader diverifikasi di
  dalam APK (poin 1).
- Lisensi Unity Personal sempat lepas lagi di awal (exit 198); diaktifkan ulang gratis
  `license activate --personal --accept-eula`, tanpa kartu/Pro.

## Minus jujur

- **Belum dites di HP fisik.** FPS, rasa kontrol, multi-touch, dan tampilan akhir
  (terang streak, bloom, showroom) belum terbukti; screenshot headless Unity kosong
  (NullGfxDevice), jadi QC visual mengandalkan kode + assert, bukan mata.
- Draw call trek naik (240 mesh, mayoritas ter-cull); tier Rendah di HP lemah belum terukur.
- HUD AAA baru sebagian (poin 9); font masih bawaan.
- Build shader varian lama (±26 menit) karena keeper Complex Lit — hanya biaya build,
  bukan runtime.
