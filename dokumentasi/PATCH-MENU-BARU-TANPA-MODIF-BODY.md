# Patch Menu Baru + Hapus Modifikasi Body (1 Jan 2027, tanpa build)

Perintah Idin: bangun ulang tata letak menu seperti gambar referensi,
hilangkan sistem modifikasi body, sisakan upgrade performa. Patch saja,
build hanya ketika Idin suruh. Versi tetap 0.9.4 code37.

## Menu utama (seperti gambar)
- Logo MIDNIGHT / RUSH bertumpuk kiri atas + garis slash magenta +
  STREET RACING cyan.
- Menu miring kiri: MULAI BALAP (biru menyala, ikon bendera), JELAJAH
  (pin), GARASI (mobil), PILIH ARENA (ring), PENGATURAN (gear), chevron
  kanan. Semua ke fungsi lama yang sama.
- Koin kanan atas: ikon koin emas + angka + tanda +.
- Profil PEMBALAP 01 / LV / koin + bar level kiri bawah.
- Kanan bawah: SPRINT A-B | TIME TRIAL | BLACKLIST sebaris, di bawahnya
  bar info arena (nama arena • Balap Cepat • lap/sprint).
- Mobil 3D pemain tetap tampil kanan (showroom lama), latar kota malam.
- Tombol GARASI PRIBADI di menu dihapus (tetap ada di dalam Garasi);
  ENDGAME digeser ke atas deret kanan bawah.

## Modifikasi body dihapus
- Katalog part hanya kategori performa: Ban Performa, Mesin, Turbo, ECU,
  Transmisi, Suspensi, Rem, Nitro.
- Dihapus: katalog-bodykit.json + katalog-detail.json (+.meta); entri velg
  dibuang dari katalog-velg-ban.json (sisa 3 ban performa). Backup JSON +
  script lama di backup-sebelum-menu-body/.
- Garasi Pribadi/Toko: tab hanya UPGRADE + TUNING (TAMPILAN/STIKER hilang);
  layar TUNING & PART jadi UPGRADE & TUNING, tab hanya TURBO + TUNING
  (PART/CAT+/BODI hilang).
- Garasi: bagian LIVERY/STIKER dihapus, tab jadi CAT WARNA; cat warna
  tetap berfungsi. Tombol STIKER dihapus.
- Visual body kit/spoiler/underglow/stiker/velg/stance/lampu tidak lagi
  dipasang di showroom, balap, maupun thumbnail; penalti grip stance mati.
- Save lama aman: part body lama tidak dikenal katalog (diabaikan, tidak
  berpengaruh), livery dinolkan saat normalisasi, field save tidak dihapus.

## Verifikasi
Unity 6000.7.1f1 batchmode compile saja (lisensi Personal diaktifkan ulang
gratis setelah exit 198): exit 0, 0 error CS. Tidak dibuild, belum dites HP.
