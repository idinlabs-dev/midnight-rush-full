# Midnight Rush v0.8.1 — Gerbang B Final + Rombak Arena Kota Neon & Jalan Tol (Patch User)

- Patch: `midnight-rush-arena-fix_0_1ioz.zip` (9.318.790 byte, dari user), root
  `midnight-rush-gerbang-b/`, basis v0.8.0. Patch tidak menyebut versi baru
  (changelog basis tetap 0.8.0 code 29), jadi versi dinaikkan ke **0.8.1
  versionCode 30** di `BuildSetup.cs` agar bisa menimpa v0.8.0.
- Diterapkan: isi `midnight-rush-gerbang-b/project/` ditimpa ke project utama
  (tanpa penghapusan). Assets baru patch wajib masuk dan sudah masuk:
  `Resources/MRReal/` (43 tekstur foto + `kota.bytes` + `tol.bytes`),
  `Resources/MRShaders/MRRealGlow.shader`, `Resources/GerbangB/` 4 JSON,
  `Scripts/GerbangB/` 11 file, `Scripts/MRWorld/MRReal.cs`,
  `Editor/MRRealImport.cs`. Tidak ada folder assets kosong di patch;
  `ArenaCikampek/` tidak ada di patch sehingga assets Cikampek project utama
  utuh tidak tersentuh.
- Patch tidak berisi `UniversalRenderPipelineGlobalSettings.asset`;
  stripping proyek dipertahankan (`m_StripUnusedVariants: 1` terverifikasi).
  ShaderKeeper jalan lewat SetupProject seperti sebelumnya.
- `MRRealImport.cs` adalah `AssetPostprocessor`: mengatur import tekstur
  `Resources/MRReal/Tex/` otomatis (sRGB kecuali `_n`, mipmap, aniso 8,
  maks 2048, wrap Repeat/Clamp PNG alpha) saat Unity mengimpor aset baru
  dalam build ini. Tidak perlu dijalankan manual.

## Isi patch menurut dokumennya (`docs/LAPORAN-GERBANG-B.md` + `docs/PERBAIKAN-GRAFIS-ARENA.md`)

Gerbang B lengkap sesuai roadmap:
- Cutscene in-engine 3,6 dtk: knalpot low-angle → orbit bodi → pan ke Raja;
  letterbox, judul misi + nama Raja, LEWATI (+ Back Android), tanpa MP4.
- JELAJAH Kota Neon: tombol menu; tanpa AI lawan/countdown/lap/posisi/finish;
  traffic 3/5/7 sesuai kualitas; KELUAR.
- Bengkel drive-in: bangunan PBR, rolling door, zona + beacon cyan; masuk
  pelan → Garasi (cat, upgrade, Pilih Mobil) → meluncur keluar ke jalan.
  `splineS` dikunci 200 di `bengkel-kota-neon.json`.
- Koin/beli/kunci: pemain baru 3.000 koin + STREET TUNER; kartu terkunci
  menampilkan harga; konfirmasi 2x ketuk. Pemain lama grandfather (semua
  mobil terbuka, koin & level utuh). Bonus kemenangan pertama per arena 1.500.
- Upgrade mesin/ban/rem/nitro tingkat 0–3 per mobil; tingkat 0 = rasa stok.
- Save v2: tulis `.tmp` + flush → rename; `.bak`; pulih dari `.tmp`/`.bak`;
  file rusak disimpan `.rusak`.

Rombak arena (tekstur foto CC0 ambientCG/Poly Haven + gambar AI):
- Kota Neon: ruko beretalase, menara fasad berjendela menyala, kanopi/pilar/
  AC/papan neon/billboard, pembatas beton, aspal basah, lampu jalan, palem.
- Jalan Tol: siang cerah, aspal bertekstur, median beton, jalur lawan, pagar
  W-beam, sawah, pohon, pabrik, warung, tiang listrik, rambu, jembatan,
  gerbang tol. Banner kiri Jalan Tol digeser 12 m.
- Tidak diubah: Cikampek–Purwakarta, Ngarai Gurun, Pegunungan, fisika, AI,
  save. `MRWorld.cs` jadi `partial` + panggilan `TryMakeReal`; bila aset
  tidak lengkap game memakai dunia lama (`[MR_REAL] aset tidak lengkap`).
- Catatan patch: sebagian papan toko AI memuat nama mirip merek nyata —
  ganti sebelum rilis publik. Ukuran dunia: Kota ±94 rb, Tol ±159 rb segitiga.

## Audio: hook v0.8.0 disambungkan ulang (penting)

`Game.cs` patch berbasis Day 2 tanpa hook audio, jadi menimpanya apa adanya
akan membunuh sound pack yang sudah terbukti bunyi bagus di HP user.
Hook v0.8.0 dipasang ulang ke `Game.cs` baru (21 titik) + 1 di
`GerbangB/MRJelajah.cs` (nitro Jelajah) + 1 di
`GerbangB/BootstrapGerbangB.cs` (sting rival saat cutscene mulai, API yang
sebelumnya belum tersambung). Gameplay patch tidak diubah; yang diganti hanya
suara prosedural lama menjadi sound pack, persis pola v0.8.0:
UI click/back/select, garasi + narator modifikasi, narator arena di Pilih
Mobil, countdown narator/beep/GO, mesin idle/mid/high + drift + nitro +
tabrakan, pause/resume/keluar, finis juara/kalah. Di mode Jelajah tidak ada
narator countdown (memang tanpa countdown), mesin tetap bunyi lewat
`UpdateAudio`. Selama cutscene mesin idle sound pack, prosedural dimatikan.
- `Assets/Resources/Audio/` utuh 36 file (26 WAV + 9 MP3 narator + README),
  tidak ditimpa/dihapus patch (terverifikasi daftar file sebelum/sesudah).
- `MRAudioPack.cs` perbaikan v0.8.0 utuh (patch tidak membawanya).

## Build

- Versi 0.8.1 code 30 (aapt2 terverifikasi), arm64 IL2CPP, GLES3,
  build errors=0 warnings=82 (MR_BUILD Succeeded; BuildPlayer 6 menit 37 detik,
  total proses Unity 18 menit 55 detik).
- APK: `build/midnight-rush-v0.8.1.apk` — **156.602.911 byte**
  (naik dari 141.122.011 di v0.8.0 karena tekstur foto MRReal).
- Cert SHA-256 `f9cef686…aeb` identik v0.8.0 (apksigner, dua APK
  dibandingkan) — overlay, save aman.
- Tanpa QC sesuai perintah: tidak ada FlowTest/SimTest/QC bot/screenshot.
  Gerbang B + arena baru belum terbukti di HP — itu verdict user setelah install.
- Catatan build: lisensi Unity Personal sempat lepas (exit 198), diaktifkan
  ulang gratis (`license activate --personal --accept-eula`). Build lewat
  `tools/unity-exec-proxy.sh` BuildSetup.BuildApk.
- Belum diupload Drive (parent yang upload).
