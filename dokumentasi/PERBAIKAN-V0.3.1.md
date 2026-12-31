# Midnight Rush v0.3.1 — Perbaikan Dunia Kosong di Android

Tanggal: 29 Des 2026. APK: `build/midnight-rush-v0.3.1.apk`, **74.651.316 byte**, build errors=0,
`com.idin.midnightrush`, versionName 0.3.1, versionCode 7, arm64-v8a, IL2CPP,
certificate SHA-256 `f9cef686…aeb` identik v0.3.0 (apksigner, overlay, save aman), graphics API Android GLES3 saja (m_APIs=0b). Belum diupload — parent yang upload Drive.

## Gejala di HP user (v0.3.0, bukti screenshot + video)

- Menu/garasi/pilih mobil: showroom kosong gradien, mobil tidak tampil.
- Balap Kota Senja: tanah coklat polos + potongan jalan hitam + satu papan
  chevron; tanpa mobil pemain/lawan, gedung, barrier, banner Idin.
- HUD/minimap/autoplay/fisika jalan, kecepatan naik, percikan tabrakan muncul.

## Diagnosis dari bukti (kandidat Lovable Chat diuji ke kode/APK)

Catatan diskusi: `CATATAN-DISKUSI-v030-android-kosong.md`. Hasil uji:

1. **Pemuatan file runtime (StreamingAssets/jar:file) — TERCOREK.** Kode tidak
   memakai StreamingAssets/Addressables/UnityWebRequest sama sekali. GLB 9 mobil
   diimpor di Editor (glTFast ScriptedImporter) jadi prefab di `Resources/Models/`,
   banner tekstur Resources. Tidak ada pemuatan file runtime yang bisa gagal di APK.
2. **Bake PBR GPU compute/AsyncGPUReadback — TERCOREK.** PbrLibrary murni CPU
   (`Texture2D RGBA32 + SetPixels32 + Apply`), tanpa compute/readback/RT float.
3. **Shader.Find null — TERCOREK sebagai penyebab utama.** Lit/Unlit/Complex Lit/
   Skybox/glTF ada di Always Included + material penjaga ShaderKeep; kalau null,
   `new Material(null)` throw dan HUD/fisika ikut berhenti — tidak terjadi.
   **Varian keyword runtime tetap risiko nyata:** DayLookFix menukar cat ke
   Complex Lit dan menyalakan `_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A` saat runtime;
   kombinasi itu tidak terjaga material aset. Di v0.3.1 keduanya dimatikan dan
   ShaderKeeper menambah penjaga Lit full-keyword, ComplexLit clearcoat+detail,
   Unlit transparan, dan shader glTF.
4. **IL2CPP stripping/plugin native — kecil.** GLB sudah jadi prefab Editor,
   tidak ada decoder Draco/KTX runtime; lib arm64 lengkap di APK.
5. **Jalur render Android — KANDIDAT TERKUAT.** Pola screenshot (skybox + tanah +
   HUD tampil, objek opaque hilang, objek transparan chevron lolos) cocok dengan
   depth/framebuffer rusak, bukan objek tidak dibuat (fisika/tabrak/minimap AI
   jalan, sensus QC renderers ratusan). v0.3.0 Android = Vulkan+GLES3, FSR
   upscale + renderScale, Native Render Pass ON, MSAA tier atas. QC Linux
   OpenGLCore llvmpipe bahkan sudah memaksa renderScale 1 + Linear karena
   FSR di llvmpipe membuat framebuffer tidak clear (catatan di QcBot) — jadi
   gerbang QC kemarin secara aktif menyembunyikan jalur render HP.

## Perbaikan v0.3.1

- **Android GLES3 saja** (`PlayerSettings.SetGraphicsAPIs`), Vulkan dibuang.
- **FSR dimatikan** (Linear upscale), **Native Render Pass OFF** di
  Mobile_Renderer, **MSAA off** semua tier.
- DayLookFix: swap Complex Lit runtime OFF, keyword smoothness-channel runtime
  dibuang.
- ShaderKeeper: penjaga varian baru (Lit normal+metallic+emisi+detail,
  ComplexLit clearcoat+detail, Unlit transparan, glTF pbr/unlit).
- **Showroom/garasi/pilih mobil menampilkan model asli kelas terpilih**
  (sebelumnya mobil dasar); ganti kartu mobil membangun ulang model showroom,
  cat/livery tetap live.
- Log diagnosis baru `DiagLog`: `[MR_DIAG]` (API/GPU/quality/URP),
  `[MR_SHADER]` found/supported per shader wajib, `[MR_CENSUS]` renderers/
  enabled/visible/mobil/banner tiap balap mulai — untuk logcat HP berikutnya.
- QcBot sekarang memakai konfigurasi render Android v0.3.1 (renderScale 0.85 +
  Linear + MSAA off), bukan skala 1.

## Gerbang QC

- FlowTest PASS (termasuk showCar ada, banner, shader ada), SimTest SIM_ALL_OK.
- QC Player Linux: bot menu → garasi → pilih arena/mobil (TORO WEDGE) →
  balap 4 arena AUTOPLAY → medium + kokpit → pause → finis 2 lap:
  **QC_LOLOS**, 25 screenshot `qc/v031/`, contact sheet
  `qc/v031-contact-sheet.png`, luma `qc/v031/luma.txt`.
  Sensus: Kota renderers=466 visible=93, Tol 841/162, Pegunungan 939/290,
  Gurun 806/303; carRenderers=49 dan bannerRenderers>0 di semua arena.
- Cek mata contact sheet: mobil Huracán tampil di menu/garasi/pilih mobil,
  dunia 4 arena lengkap (gedung/barrier/banner/mobil lawan beragam), debu
  Gurun, HUD netral.

## Kenapa QC Linux kemarin tidak menangkap, gerbang tambahan

QC Linux = OpenGLCore llvmpipe + renderScale dipaksa 1 + Linear, sedangkan HP =
Vulkan/GLES + FSR + native render pass. Jalur yang rusak tidak pernah dilewati
QC. Gerbang tambahan v0.3.1: (1) konfigurasi render QC disamakan Android,
(2) verifikasi APK: graphics API GLES3 saja, shader wajib + keyword penjaga ada
di data APK, (3) log [MR_DIAG]/[MR_SHADER]/[MR_CENSUS] untuk logcat HP,
(4) tes HP user tetap wajib sekali — FPS/touch/GLES driver HP belum terbukti
dari VM ini, tidak diklaim.

## Jarak ke ekspektasi visual user (jujur)

Target: fotorealistik NFS/Forza (drift pegunungan sunset, kota malam basah
refleksi neon, kejaran polisi Heat, studio grid, showroom neon). v0.3.1 belum
fotorealistik: lingkungan masih prosedural sederhana, Kota Senja paling gelap
(luma medium 28), kokpit cyan kasar, belum ada polisi/Heat, refleksi jalan
basah dan motion blur belum sekelas ekspektasi. Yang dikejar versi ini:
render Android tampil dulu; arah visual berikutnya dari fondasi yang tampil.
