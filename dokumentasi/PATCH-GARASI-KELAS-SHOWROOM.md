# Patch Garasi Remake + Kelas/Showroom/Dragon — diterapkan, TIDAK dibuild

Versi tetap 0.9.4 code37. Unity 6000.7.1f1 batchmode compile: exit 0, 0 error CS.
Belum dites HP (belum build, sesuai aturan Idin).

## Patch 1 — Garasi remake
- Layar GARASI baru: daftar mobil kiri (15 aktif + Dragon March terkunci paling atas),
  mobil 3D panggung putar tengah, panel brand/nama/kelas/stat kanan, UPGRADE kuning,
  TENTANG MOBIL INI kiri bawah, kartu CAT & LIVERY / TUNING & PART / PILIH MOBIL kanan bawah.
- Mode warna: 8 warna preview langsung tersimpan per mobil, jenis cat, livery, stiker.
- Dragon March indeks 42 terkunci, tidak dijual, tidak traffic.
- File baru: Scripts/Garasi/BootstrapGarasi.cs, MRDragonMarch.cs,
  Resources/Garasi/tentang-mobil.json.
- Backup tertimpa: backup-sebelum-garasi-remake/ (23 file).

## Patch 2 — Kelas mobil, SHOWROOM, Mr. Idin The Dragon
- Kelas 16 mobil stok→maks di Resources/Kelas/kelas-mobil.json + MRKelasMobil.cs.
  Terhebat Dragon March X 86,7→99,5 (378→420 km/j), lalu Arjuna Jesko S, Albion Valkyrie.
  Mobil murah punya keahlian sendiri (nitro irit, grip kasar, drift isi nitro, dorongan nitro).
- Menu SHOWROOM baru (tombol di menu utama sesudah PENGATURAN): 16 mobil, preview putar
  + lampu sorot, kelas + 6 stat sekarang→maksimum, 8 warna, Dragon pratinjau terkunci.
- Raja #15 Raka diganti Mr. Idin THE DRAGON, mobil dragon_march, arena Cikampek,
  hadiah 15.000. Dragon terbuka permanen setelah menang, stok 378 = maks tertinggi
  mobil lain, maks upgrade 420. Bos rubber-band + nitro, angka awal belum tuning HP.
- Save: field idinTerkalahkan, array 43 mobil, save lama aman. Yang dulu kalahkan Raka
  tetap harus kalahkan Mr. Idin.
- File baru: Scripts/Kelas/MRKelasMobil.cs, BootstrapShowroom.cs, MRRajaIdin.cs,
  Resources/Kelas/kelas-mobil.json.
- Backup tertimpa: backup-sebelum-kelas-showroom/ (18 file).

## Penggabungan (kedua patch basis repo lama 3d784a0)
Kemajuan lokal dipertahankan, tidak dimundurkan:
- Menu utama baru, arena hanya Cikampek, museum kosong/model dibuang,
  kerusakan mobil mati, modifikasi body dihapus, model mobile 16 mobil.
- Dragon GLB lokal (2,76 MB, versi mobile terbaru Idin) dipertahankan,
  bukan diganti versi patch garasi (2,10 MB).
- Kunci Dragon dua patch disatukan: idinTerkalahkan + rajaTerkalahkan[14] sinkron.
- Tombol STIKER BEBAS / VELG LAMPU STANCE diarahkan ke tab PART konteks tampilan
  (tab lama sudah dihapus lokal).
- Pratinjau upgrade di garasi memakai angka kelas.
