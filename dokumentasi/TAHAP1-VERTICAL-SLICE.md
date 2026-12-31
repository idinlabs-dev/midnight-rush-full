# Midnight Rush — Tahap 1: Vertical Slice (29 Des 2026)

APK: `build/midnight-rush-v0.1.0.apk` — **51.058.093 byte (48,7 MB)**, release,
errors=0, IL2CPP ARM64, ASTC, landscape terkunci (portrait mati),
package `com.idin.midnightrush`, versi 0.1.0, label "Midnight Rush"
(terverifikasi aapt2 + isi APK 473 file).

## Yang berfungsi
- **Splash** (turunan konsep kota neon) → **Menu Utama** Bahasa Indonesia:
  MIDNIGHT RUSH, profil Pembalap 01 + level, saldo koin, tombol
  MULAI BALAP / GARASI / PILIH ARENA / PENGATURAN (semua bekerja),
  mobil 3D showroom berputar di podium neon.
- **Pilih Arena**: 4 kartu dari gambar konsep Idin; Kota Neon playable,
  Jalan Tol / Pegunungan / Ngarai Gurun bertanda SEGERA (tidak bisa dipilih).
- **Pilih Mobil**: showroom 3D mobil asli berputar + stat
  Kecepatan/Akselerasi/Handling/Nitro + GUNAKAN MOBIL; 6 kartu kelas,
  Street Tuner playable, 5 lain SEGERA.
- **Garasi**: 8 warna cat metalik + 4 livery (Polos, Rushworks Slash,
  Volta Blocks, Neon GP Checker) — berubah nyata di showroom & saat balap,
  tersimpan.
- **Pengaturan**: kualitas Tinggi/Sedang/Rendah benar-benar mengubah
  render scale (100/85/68%), bayangan, MSAA, bloom/motion blur, partikel;
  tersimpan. Atribusi lisensi model tampil di layar ini.
- **Balap Kota Neon**: trek loop **1.312 m**, 2 lap, aspal basah PBR
  (albedo+normal+mask smoothness genangan), marka overlay, trotoar,
  pembatas beton berreflektor cyan, gedung bertekstur jendela menyala
  (albedo+emissive, 4 varian fasad), papan neon orisinal
  (Rush Hotel, Neon Bar, Volta, Karaoke 88, dst), billboard, lampu jalan
  halo + kolam cahaya, streak pantulan neon cyan/magenta di aspal basah,
  chevron tikungan, gerbang start + banner, skyline silinder + fog malam.
- **3 AI lawan** (model sama, warna/livery beda) mengikuti spline,
  kecepatan dari kelengkungan tikungan, pindah jalur, menghindar pemain,
  rubber-banding halus ±7%.
- **Kontrol sentuh persis konsep**: ‹ › besar kiri bawah, REM & GAS kanan
  bawah, NITRO bulat di atasnya, jeda kanan atas (Lanjut/Ulang/Keluar),
  multi-touch (gas+belok+nitro bersamaan), speedometer km/jam, posisi,
  lap, minimap dari spline + titik mobil, skor drift, bar nitro.
- **Feel**: akselerasi/rem responsif, kemudi tergantung kecepatan,
  drift rem+belok (asap ban + skor + isi nitro), nitro (api knalpot biru,
  FOV kick, chromatic + motion blur di Tinggi), tabrakan pembatas/AI
  (percikan api, pantulan, perlambatan, guncangan kamera), skid marks,
  hitung mundur 3-2-1-GO, finis → layar hasil (posisi, waktu, lap
  tercepat, hadiah koin + bonus drift) + BALAP LAGI / KEMBALI KE MENU.
- **Audio prosedural** (tanpa aset berlisensi): mesin pitch ikut RPM,
  nitro, tabrakan, beep hitung mundur, decit drift.
- **Save JSON** persistentDataPath (koin, level, cat, livery, kualitas,
  rekor lap, statistik) tulis atomik.
- **Post**: ACES tonemapping, bloom terkontrol, vignette, fog,
  reflection ambient; ikon aplikasi dari turunan konsep.

## Mobil (kejujuran aset)
Model **"Car Concept" © 2024 Darmstadt Graphics Group GmbH, lisensi
CC BY 4.0** (Khronos glTF Sample Assets) — diverifikasi dari README sumber,
atribusi tampil di Pengaturan. Bukan kotak/low-poly: bodi smooth, interior
penuh (jok, dasbor, setir), kaca, spion, lampu emissive, velg+ban bertekstur
+cakram+kaliper, roda terpisah bisa berputar & belok.
Diproses di Blender: emblem/plat berlogo Khronos dihapus, ditambah spoiler
GT karbon, diffuser+ sirip, splitter depan, knalpot ganda krom.
- Pemain: **141.198 segitiga**, tekstur maks 1024.
- AI: **49.554 segitiga** ×3, tekstur maks 512.
Cat diganti material metalik glossy (metallic 0,72, smoothness 0,88) warna
garasi; kaca reflektif transparan; lampu depan/belakang emissive menyala.
Preview render Blender: `qc/car-final-front34.png`, `car-final-rear34.png`,
`car-final-side.png`, tekstur: `qc/textures-contact-sheet.jpg`.

## Verifikasi (angka, bukan klaim)
Simulasi headless Unity (`BuildSetup.SimTest`, logika sama dengan game):
- Trek 1.312,2 m, 524 sampel spline.
- Akselerasi 12 dtk → 197 km/jam; belok 2 dtk → heading +54°.
- Drift terdeteksi, skor 68 dalam 2 dtk, nitro terisi 0,20→0,31.
- Nitro: 184 → 281 km/jam, meter terkuras 1,0→0,10.
- Rem sampai berhenti lalu mundur −9 m/s.
- AI 2 lap: 64,4 dtk (rata-rata 146,7 km/jam).
- Autopilot pemain 1 lap penuh di trek: 33,0 dtk, 3× senggol pembatas.
- Save round-trip JSON: OK persis.
- Orientasi model dicek di Unity: roda depan +Z, bounds 2,73×1,51×4,62 m.
- APK: build Succeeded errors=0 (31 mnt 37 dtk IL2CPP pertama),
  manifest terverifikasi aapt2.

## Placeholder / belum (jujur)
- **Belum diuji di HP fisik** — headless Unity screenshot blank
  (NullGfxDevice, terbukti di proyek Karawang); QC visual lewat render
  Blender + audit angka. FPS & rasa kontrol menunggu tes Idin.
- 5 kelas mobil & 3 arena lain: kartu SEGERA saja (sesuai lingkup slice).
- Mode Drift/Kejaran Polisi/Duel belum ada (Balap Cepat saja).
- Upgrade performa, ganti velg/spoiler, neon kolong bisa-ganti: belum
  (neon kolong cyan selalu menyala).
- Livery decal bidang datar di pintu — bisa sedikit melayang/menembus
  lengkung bodi dari sudut tertentu.
- Refleksi aspal basah = streak aditif + smoothness PBR, bukan planar
  reflection sungguhan. Hujan tidak ada.
- AI tidak drift dan tidak menabrak pembatas (mengikuti spline).
- Suara mesin sintesis sederhana, bukan rekaman.

## Cara main
Install APK → splash → MULAI BALAP → GUNAKAN MOBIL → hitung mundur →
tahan GAS, belok ‹ ›, REM+belok di tikungan tajam untuk drift (isi nitro),
tahan NITRO di lurusan. Selesaikan 2 lap lawan 3 AI; koin & bonus drift
masuk saldo dan tersimpan. Garasi untuk cat/livery, Pengaturan untuk
kualitas grafik.
