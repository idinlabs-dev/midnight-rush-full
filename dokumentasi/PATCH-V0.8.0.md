# Midnight Rush v0.8.0 — Fix Day 2 (Patch User) + Audio Tersambung

- Patch: `midnight-rush-source-fix-day2_0_ioam.zip` (26.949.189 byte, dari user), basis v0.7.0.
  Changelog patch menyebut **versi 0.8.0 versionCode 29** (bukan 0.7.1), diikuti apa adanya.
- Diterapkan: isi `midnight-rush-source-fix-day2/project/` ditimpa ke project utama.
  Folder assets kosong di source (Models/MRWorld/Tex/Textures/UI, hanya penanda KOSONG)
  TIDAK menimpa assets asli. `ArenaCikampek/` sama persis patch (tidak ada file ekstra).
  Isi Day 2: kotak putih bawah lawan, bayangan kolong prosedural (MRBlobShadow),
  lawan tidak kembar + livery (OpponentStyle), thumbnail mobil dari model 3D
  (CarThumbnails), stat/copy Pilih Mobil, kabut Jalan Tol + detail aspal
  Pegunungan/Gurun (ArenaAtmosphere, MRRoadDetail), asap ban + api nitro,
  minimap titik lawan sewarna + countdown naik.
- `UniversalRenderPipelineGlobalSettings.asset` dari patch TIDAK diterapkan;
  stripping proyek dipertahankan. ShaderKeeper.Run() jalan lewat SetupProject.
- Audio utuh: 36 file di `Assets/Resources/Audio/` (26 WAV + 9 MP3 narator +
  README-AUDIO.md) tidak dihapus/ditimpa patch.

## Audio: akar masalah v0.7.0 + perbaikan

Di v0.7.0 audio tidak bunyi di HP user. Temuan:
1. Semua klip ter-import dengan `preloadAudioData: 0` — klip belum dimuat saat
   `PlayOneShot` pertama dipanggil (intro 0,6 dtk setelah boot), putaran pertama
   bisa jatuh sebelum data selesai dimuat.
2. Yang disambungkan cuma intro sekali + API `Play()` yang tidak pernah dipanggil
   kejadian mana pun; kejadian lain masih beep/mesin prosedural volume kecil
   (0,16–0,5) dari kode lama, bukan sound pack user.
Klip sebenarnya ada di APK v0.7.0 (terverifikasi di isi APK) dan Boot terdaftar,
jadi bukan klip hilang/stripping.

Perbaikan v0.8.0 (`MRAudioPack.cs` ditulis ulang + hook minimal di `Game.cs`,
gameplay tidak diubah):
- Semua 35 klip di-preload (`Resources.LoadAll` + `LoadAudioData()`) saat boot;
  meta import 35 file audio diset `preloadAudioData: 1`.
- AudioListener dipastikan ada & tunggal, `AudioListener.volume = 1`,
  semua AudioSource 2D (spatialBlend 0), volume 1, tidak mute.
- Pemetaan kejadian → suara:
  - Intro: narator "Midnight Rush by Idin Iskandar" saat game mulai.
  - UI: ui_click (tombol), ui_back (KEMBALI), ui_select_car (pilih arena/mobil/cat/livery).
  - Garasi: garage_door_open + narator "Selamat datang di ruang modifikasi mobil".
  - Masuk Pilih Mobil: narator arena (Kota Neon/Pegunungan/Ngarai Gurun/
    Cikampek-Purwakarta; Jalan Tol tidak ada file naratornya).
  - Countdown: narator "3,2,1,Go" + race_countdown_beep tiap angka +
    race_countdown_go saat GO.
  - Mesin: engine_idle/mid/high_loop crossfade + pitch mengikuti kecepatan/gas;
    gear_shift_upshift saat naik gigi; mesin prosedural lama dimatikan.
  - Drift/rem tajam: tire_screech_loop. Gesek dinding: wall_scrape_loop.
  - Nitro: nitro_ignite saat menyala + nitro_loop selama aktif.
  - Tabrakan dinding/AI: collision_light/heavy mengikuti kerasnya benturan.
  - Finis: race_finish_win + narator "Selamat Anda juara pertama" (posisi 1),
    race_finish_lose (bukan juara), bounty_gain untuk hadiah koin.
  - Pause/resume/keluar balap: loop audio ikut pause/berhenti.
  - Polisi/heat/bounty: mode Kejaran Polisi belum ada di gameplay saat ini,
    jadi sirine/heat_up/busted/evaded/narator dikepung polisi disiapkan sebagai
    API (`PoliceChaseStart/HeatUp/Busted/Evaded`) siap sambung begitu modenya ada.
    ui_locked/ui_purchase_unlock/cutscene_rival_sting juga API siap pakai
    (semua mobil terbuka, belum ada beli/kunci/cutscene Raja).

## Build

- Versi 0.8.0 code 29, arm64 IL2CPP, GLES3, build errors=0 warnings=82
  (MR_BUILD Succeeded, total proses 23 menit 5 detik; BuildPlayer 21 menit 7 detik).
- APK: `build/midnight-rush-v0.8.0.apk` — **141.122.011 byte**.
- Cert SHA-256 `f9cef686…aeb` identik v0.7.0 (apksigner terverifikasi) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
  Audio belum terbukti bunyi di HP — itu verdict user setelah install.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan ulang
  gratis. Build pertama dihentikan di tengah untuk menyambungkan audio, lalu build ulang.
- Belum diupload Drive (parent yang upload).
