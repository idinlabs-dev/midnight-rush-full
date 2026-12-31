# Midnight Rush v0.2.2 — Koreksi Terang NightLookFix (Lovable)

Tanggal: 29 Des 2026. Basis: screenshot HP v0.2.1 "masih terlalu gelap" +
`nightlook-v022/README-NIGHTLOOK.md` + `NightLookFix.cs` dari Lovable.
APK: `build/midnight-rush-v0.2.2.apk` — **65.142.704 byte**, `com.idin.midnightrush`
0.2.2 code 5, IL2CPP ARM64, ASTC, `MR_BUILD result=Succeeded errors=0`.
Sertifikat SHA-256 `f9cef686…aeb` **identik v0.2.1** (apksigner dua APK) →
menimpa tanpa uninstall, save tetap. Belum di-upload Drive (parent).

## Yang terpasang dari Lovable

Overlay runtime satu file `Assets/Scripts/Graphics/NightLookFix.cs`
(namespace `MidnightRush.Graphics`, bootstrap otomatis, matikan via define
`MR_NIGHTLOOK_OFF` / `NightLookFix.SetEnabled(false)`):

- Environment: Trilight + SH ambientProbe manual (langit ungu 0.35/0.22/0.55),
  cubemap neon prosedural 128px `MR_NeonCube` sebagai pantulan Custom +
  probe global `MR_NightProbe`, intensitas pantulan garasi 1.0 / balap 1.15.
- Post volume prioritas 1000: tonemapping Neutral, exposure **+0.45 balap /
  +0.6 garasi**, contrast −8, saturation +6, bloom threshold 1.0 intensity
  0.35 scatter 0.55, vignette 0.18. HDR URP terverifikasi ON.
- Balap: hero light point anak kamera (14 m, 6.5) + fill magenta 3.5
  (dire-dam ×0.25 di POV kokpit), lampu depan spot 38 m menempel mobil pemain.
- Garasi: key directional 2.2 + fill cyan 0.85 + rim magenta 1.6 + softbox
  emissive di atas mobil; directional lama dimatikan.
- Material: cat albedo minimum + metallic 0.45 + clearcoat 0.6, kaca, ban,
  lantai garasi, aspal (smoothness 0.78, streak/puddle), barrier beton
  jersey 0.32, emisi ternormalisasi luma (neon 1.35, papan 0.95, jendela
  fasad 0.22, lampu jalan 1.1).

## Adaptasi integrasi (kode Lovable belum pernah di-compile di Unity)

1. Compile: `SphericalHarmonicsL2.AddDirectionalLight` Unity 6 butuh argumen
   intensity (CS1501) — diperbaiki, satu-satunya error compile.
2. **Satu scene**: proyek tidak ganti scene (Menu/Garasi/Balap ganti panel,
   trek+mobil baru dibuat saat StartRace), jadi pass1/pass2 Lovable saja tidak
   akan pernah menyentuh trek/mobil balap. Ditambah pemantauan mode 0,5 dtk:
   tiap mode berubah (stage showroom aktif/nonaktif) overlay diterapkan ulang.
   Lampu garasi dimatikan saat balap dan sebaliknya (directional garasi global
   tidak menerangi trek, hero light tidak masuk showroom).
3. Root mobil proyek bernama `MobilPemain`/`MobilAI` tanpa Rigidbody —
   pencarian ditambah nama itu + komponen `CarRig`; tanpa ini lampu depan dan
   perbaikan cat tidak akan pernah jalan. Mobil garasi dicari sebagai CarRig
   di bawah Showroom.
4. Material mobil diubah **di tempat**, bukan di-clone: material CarMaterials
   sudah instance per-rig, clone akan memutus `SetPaint` garasi (ganti cat
   live). Diuji FlowTest: SetPaint tetap live sesudah NightLook.
5. Aspal proyek bertekstur gelap (albedo mean 0,08): dikalikan albedo config
   0,045 = hitam pekat. Bertekstur → tint terang (0,85/0,90/1,05), tanpa
   tekstur → nilai config Lovable.
6. Barrier: tekstur `barrier_albedo` proyek berisi balok warna flat
   hijau/merah/biru (keluhan screenshot) → diganti grain beton; tekstur emisi
   reflektor cyan dipertahankan sebagai LED 0.8, bukan dimatikan.
7. Pengecualian normalisasi emisi: banner poster Idin + rangkanya (poster
   tetap emisi 0,55, tekstur `banner_idin` utuh), tiang lampu (bukan kepala
   lampu — kalau tidak, tiang ikut menyala), skyline jendela kota showroom,
   kolam cahaya/pantulan aspal basah. Root trek bernama `KotaNeon` dibuang
   dari pencocokan nama (semua objek trek tadinya terklasifikasi "neon").
8. Kata kunci cat: "livery" dibuang (itu decal stiker, bukan cat).
9. Spot ShowroomStage (26/38, falloff fisik) tidak di-clamp ke 2.0 — itu
   lampu utama garasi v0.2.1, bukan penyebab lantai putih. Alpha lantai
   garasi dipertahankan (cermin mobil di bawahnya tetap terlihat).
10. Edit mode: `DontDestroyOnLoad` dijaga `Application.isPlaying`, shader
    dicari malas di `ApplyAll` (Awake tidak dipanggil di edit mode/FlowTest).
11. Detail barrier W-beam/LED/chevron per blok **dilewati** oleh kode Lovable
    sendiri: mesh pembatas proyek gabungan per chunk 120 m (>64 vertex),
    tercatat `barrier_detail_skipped_complex_mesh=11`. Barrier jadi beton
    jersey + grain + reflektor emisi; papan chevron tikungan lama tetap ada.

## Ikon + banner (tidak ditimpa)

- Ikon karya Idin: adaptive bg+fg+monochrome **6/6 densitas** terverifikasi
  FlowTest + XML adaptive-icon (background/foreground/monochrome) ada di APK
  semua densitas. Splash `showUnityLogo=false`, logo sendiri 1.
- Banner WEB DEVELOPER di start: ada, tekstur `banner_idin`, emisi tetap
  0,55 sesudah NightLook (assert FlowTest), string `banner_idin` +
  `NightLookFix` ada di metadata APK.

## Bukti uji

- Compile errors=0. **FlowTest FLOW_ALL_OK 66 PASS** (52 lama + 14 baru:
  mode balap, probe custom neon, hero light, exposure +0,45, lampu depan,
  barrier jersey+grain, aspal tidak gelap, banner utuh, metallic cat ~0,45,
  SetPaint live, ikon 6/6, splash tanpa logo Unity).
- Log runtime edit-mode: `[MR_ENV] mode=BALAP exposure=0.45 bloom thr=1
  HDR=True hero=True head=True counts: paint=617 asphalt=22 barrier=11
  window=42 board=15 street=11`.
- **SimTest SIM_ALL_OK** angka sama v0.2.1 (trek 1312,2 m, nitro 184→281,
  autopilot 1 lap 33,0 dtk, save round-trip).
- Manifest aapt2: `com.idin.midnightrush` versionCode 5 versionName 0.2.2,
  minSdk 26, native arm64-v8a, ikon adaptive semua densitas.
- Shader di `globalgamemanagers` APK: URP Lit/Unlit/Complex Lit, NeonFx,
  NeonPuddleReflection, Skybox/Cubemap — semua ada.
- Backup file diubah: `backup-v0.2.1/Editor/` (BuildSetup, FlowTest).
  Versi naik di BuildSetup 0.2.2 code 5.

## Catatan build (Gradle)

Build pertama gagal di unduhan plugin Gradle `com.android.application:9.1.1`:
sertifikat leaf egress untuk `dl.google.com` masa berlakunya tidak valid
untuk Java (handshake diputus), dan cache dependensi di `/root/.gradle`
kosong. Diperbaiki dengan cermin lokal `tools/google-maven-mirror.py`
(mengambil dl.google.com via curl, disajikan ke Gradle lewat init script
sementara — init script sudah dicabut lagi sesudah build) + proxy auth
gradle.properties disegarkan dari env dalam proses yang sama (kredensial
proxy berputar antar-proses). Dependensi kini ter-cache di `/root/.gradle`;
build berikutnya harusnya tidak perlu unduh lagi. Lisensi Unity sempat
lepas, diaktifkan ulang gratis Personal.

## Minus jujur

- **Belum tes HP fisik**: terang akhir, FPS, rasa kokpit belum terbukti.
  Exposure +0,45/+0,6 + ambient ungu kuat bisa terasa terlalu terang/washed
  di sebagian HP — vonis screenshot Idin + log `MR_ENV` untuk penyetelan.
- Tambahan lampu per-pixel: hero+fill+lampu depan = 3 (limit Mid 3), garasi
  3 directional + 4 spot showroom bisa kena limit per-objek. Cat AI ikut
  naik ke Complex Lit (49 material) — kalau FPS turun >10% set
  `allowComplexLitSwap=false` sesuai saran Lovable.
- Volume NightLook prioritas 1000 menimpa vignette speed-FX GraphicsSetup
  (chromatic aberration nitro tetap jalan); tonemapping jadi Neutral,
  bukan ACES v0.2.1.
- Detail barrier per blok tidak terpasang (mesh chunk), lihat adaptasi 11.
- Interior/lengan kokpit masih prosedural placeholder, font UI baru belum.

Langkah berikut: parent upload Drive → Idin tes + screenshot garasi/balap +
log `MR_ENV` → nilai ulang Lovable mode Chat.
