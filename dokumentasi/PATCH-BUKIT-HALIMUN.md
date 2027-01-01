# Patch Arena Bukit Halimun — diterapkan Cara B, TIDAK dibuild

Patch basis repo lama `3d784a0` (PASANG.md + LAPORAN.md dibaca dulu).
Diterapkan gabung manual ke kondisi lokal. **APK TIDAK dibuild** (versi tetap
0.9.4 code37, build hanya atas perintah Idin). Compile Unity 6000.7.1f1
batchmode: **exit 0, 0 error CS**, tanpa error shader (lisensi Personal sempat
lepas exit 198, diaktifkan ulang gratis `license activate --personal
--accept-eula`). Belum dites di HP.

Backup semua file lama tertimpa (29 file):
`backup-sebelum-bukit-halimun/` (struktur path dipertahankan).

## File baru (106 disalin dari daftar FILE-BARU.txt)

- Arena: `Scripts/Arenas/ArenaBukitHalimun.cs` (indeks 5, `MRArenaResmi`),
  `Scripts/MRWorld/BootstrapBukit.cs`, `MRBukitWorld.cs`, `MRLumpurMobil.cs`,
  `Scripts/MRAturan.cs`, `Editor/MRBukitImport.cs`.
- Aset: `Resources/ArenaBukit/` (shader MRBukit, 7 tekstur, route.txt +
  76 segmen mesh, ±17 MB di disk), `Resources/UI/arena_bukit.jpg`.
  File `.meta` dibuat Unity saat import compile.
- Data/tools: `arena-bukit/` (pratinjau, statistik, sumber OSM/elevasi,
  LAPORAN.md) + `tools/ambil_elevasi.py`, `buat_bukit_halimun.py`,
  `buat_tekstur_bukit.py`, `pratinjau_bukit.py`.
- **Tidak ditimpa:** `arena-bukit/rute-bukit-halimun.json` lokal asli Idin
  dipertahankan (versi patch adalah buatan ulang karena di repo basis tidak
  ada; salinannya tetap ada di backup).

## File lama digabung (perubahan-file-lama.patch, 26 file)

Repo lokal bukan git, jadi `git apply --3way` tidak bisa; tiap file dicek
`git apply --check`: 3 bersih langsung dipasang (Track spline terbuka,
MRRaceCamera lantai kamera, FlowTest arena 4–5), sisanya gabung manual
disesuaikan kemajuan lokal:

- **Arena hanya Cikampek + Bukit Halimun.** `ArenaId.BukitHalimun = 5`,
  `ArenaDefs.All` = 2 arena, Pilih Arena 2 kartu (Cikampek/Bukit) + atribusi
  ODbL, label menu mengikuti pilihan, `ArenaSave` menerima 4/5 saja.
  Save: `JumlahArena` 5→6 (`menangPertama` diperpanjang, data lama aman),
  `arenaIndex` 4/5 tetap, arena lama → Cikampek.
- **ArenaAktif satu pintu:** Jelajah Halimun → Bukit; Jelajah Cikampek tetap
  Cikampek (bengkel/traffic utuh); duel/kelas/tantangan mengikuti datanya
  dipetakan; balap biasa mengikuti pilihan arena. Tombol JELAJAH menu miring
  mengikuti arena terpilih. `KunciDunia`/`BangunDunia` bercabang Bukit
  (`BangunDuniaBukit` + `MRBukitWorld.Build`), preset cahaya berkabut
  DayLookFix case 5, finish Sprint Bukit = Ciptagelar, HUD sisa km + mdpl,
  Jelajah Halimun bebas dua arah tanpa lawan/finis.
- **Fisika tanah:** CarPhysics grip/traksi/rem/laju puncak/hambatan genangan/
  gravitasi tanjakan (bawaan aspal = rasa Cikampek tidak berubah), rotasi
  mobil ikut tanjakan, lumpur shader MRCar (`_Lumpur`) + cipratan.
- **AI/rubber-band lokal dipertahankan:** lawan Bukit memakai
  `MRPembalapAI` lokal (bukan AI lama patch) dengan adaptasi tanah: lat
  tikungan 18,5→8, laju puncak ×0,74, faktor tanjakan, gas/rem lebih lambat,
  jalur menyempit. Blacklist rubber-band, mobil raja terkunci, garasi/
  showroom/kelas, menu miring baru: tidak ditimpa.
- Nama arena di kartu Blacklist + tantangan kelas dipetakan; target kelas di
  Bukit ×1,7; QcBot menguji arena 4–5.

## Konflik yang diselesaikan (basis lama vs lokal)

1. `MRWorld.NodeName` sudah dihapus lokal bersama arena lama →
   `MRBukitWorld` memakai node `"MR_World"` sama seperti Cikampek (DayLookFix
   tidak menimpa material Bukit).
2. `ArenaNames` lokal semua "Cikampek-Purwakarta" (nama arena lama dihapus) →
   indeks 0–3 tetap begitu, indeks 5 "Bukit Halimun"; nama Kota Neon/Tol/
   Pegunungan/Gurun tidak dihidupkan.
3. Pemetaan patch Pegunungan/Gurun → Bukit ditolak: lokal arena lama sudah
   diarahkan ke Cikampek di save/data, jadi `Petakan` = 5 tetap Bukit,
   selain itu Cikampek.
4. Duel menang patch mengarah ke Jelajah Halimun → ditolak, tetap Jelajah
   Cikampek seperti lokal. Tombol JELAJAH patch memaksa Halimun → diganti
   mengikuti arena terpilih supaya Jelajah Cikampek + bengkel tidak hilang.
5. Hunk damage/modif patch lebih lemah dari lokal → tidak dipakai; lokal
   sudah mati total (`MRDamageBodi.Aktif=false`, `MRBodi.Aktif=false`,
   tab bodi/stiker/velg sudah dihapus, bonus part bodi sudah disaring).
6. `MRPolisi.cs` titik koma patch sudah beres lokal dan model polisi sudah
   GT3 RS final → tidak disentuh; bounty/polisi tetap mati total
   (`MRGerbangC.Aktif=false`).
7. QcBot lokal `names[a]` untuk a=4 di luar array → diperbaiki `names[a-4]`.

## Yang ditolak dari patch

- **Velg + stiker** (patch menyisakan velg/cat/stiker): velg dan stiker
  tetap dihapus total. `MRAturan.BagianBodi` + `MRBodi.KategoriBodi`
  diperluas: velg, stiker, livery, neon, knalpot, kacaFilm, stance, lampu
  ikut mati (tidak ditampilkan, tidak memberi bonus). `MRModifRig` tidak
  lagi memasang velg/bodykit/lampu. **Cat warna tetap hidup** (termasuk geser
  hue cat garasi di shader MRCar, dipertahankan saat lumpur ditambahkan).
- Arena lama, bounty/polisi, kerusakan, museum (folder Models tetap kosong),
  model mobile 16 (5 MobilBaru + 10 sport final + Dragon March): tidak
  dihidupkan/diubah.

## Belum terverifikasi

Belum build, belum dites HP: FPS/RAM, grip tanah becek, durasi sprint
(bot patch ±9–10 menit), tampilan lumpur/kabut, tata letak 2 kartu arena.
Angka fisika Bukit adalah angka awal patch, wajib tuning dari tes HP Idin.
