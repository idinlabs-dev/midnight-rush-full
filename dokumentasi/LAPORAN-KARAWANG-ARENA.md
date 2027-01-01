# LAPORAN — Arena Jelajah Karawang: kota rapat + jelajah bebas

Basis: repo `idinlabs-dev/midnight-rush-full` commit `0ff8dc7`. **Patch saja, belum build APK**, versi tidak dinaikkan.

## Cara pasang
1. Backup project (atau commit dulu).
2. Salin folder `project/` dari zip ini ke akar repo, timpa yang sama.
3. (Opsional) hapus file di `DAFTAR-HAPUS-opsional.txt` (atlas lama yang tidak dipakai lagi).
4. Buka Unity 6000.7.1f1, tunggu impor (tekstur baru otomatis ASTC 6×6), cek Console, lalu coba **JELAJAH** di Editor sebelum build.

## Apa yang berubah
**Tugas 1 — bangunan & detail**
- Bangunan dibangkitkan di HP dari data jalan (deterministik, di thread latar): ruko, toko, warung, rumah, rumah 2 lantai, perumahan, gedung, gudang, pabrik, masjid, sekolah, minimarket, bengkel, SPBU, mall, hotel, pasar, stasiun, rumah sakit, bank, kantor.
- 48 papan nama toko Indonesia + 28 papan besar, 12 warna dinding, tinggi dan atap beragam.
- Trotoar, zebra cross, garis stop, lampu jalan, lampu merah, tiang listrik + kabel, rambu, pohon, semak, rumput, pagar, gapura perumahan, motor/mobil parkir, gerobak, tenda warung, spanduk, baliho, halte, pos satpam.
- 12/12 titik khas terpasang: KCP Galuh Mas, TechnoMart, Festive Walk, Resinda Park Mall, Alun-alun (tugu + Masjid Agung), Pasar Johar, Stasiun Karawang, Stasiun Cikampek, Pasar Cikampek, Mall Karawang, Mall Cikampek, Lotte Grosir. Flyover tetap geometri asli.
- Malam: jendela dan etalase menyala, halo dan genang cahaya lampu, pantulan jalan basah.

**Tugas 2 — jelajah bebas**
- Dinding tak terlihat di tepi jalan dibuang. Termasuk jepitan di sekitar bengkel drive-in (`Batasi` lama memindahkan mobil ke "tembok depan" yang tidak terlihat), diganti dinding seukuran bentuk bengkel.
- Jalan lingkungan/gang/servis OSM ditambahkan: 4.473 km (146.607 potongan), diambil Overpass 1 Jan 2027. Jalan OSM lama tidak diubah: mesh jalan di ubin lama disalin byte demi byte, `graf.bytes` tidak disentuh.
- Lapangan, parkiran, halaman, tanah kosong, sawah, tepi sungai bisa dimasuki. 445 ubin tanah tambahan supaya tidak ada lubang.
- Grip (pengali dari aspal): tanah 0,55 · rumput/sawah 0,42 · air 0,35; laju puncak 78% / 65% / 30%.
- Yang menahan mobil hanya benda terlihat: gedung, pilar, mobil parkir, pagar dek flyover/jembatan, dinding bengkel. Batas lain hanya tepi peta kota.

## Jumlah objek
| | Sebelum | Sesudah (seluruh peta) |
|---|---|---|
| Bangunan | 28.521 | 600.593 |
| Pohon | 14.947 | ±951.000 |
| Titik khas | 12 | 12 (bentuk khusus + papan sendiri) |

Sesudah, per jenis: rumah 327.343 · warung 86.629 · rumah 2 lantai 67.419 · toko 38.852 · perumahan 36.061 · ruko 11.118 · gudang 10.639 · bengkel 7.946 · pabrik 5.577 · minimarket 4.104 · masjid 3.389 · gedung 621 · bank 334 · kantor 202 · hotel 155 · sekolah 101 · SPBU 40 · rumah sakit 25 · mall 24 · pasar 11 · stasiun 2 · tugu 1.

Properti: semak 337 rb · rumput 255 rb · pagar 164 rb · genang cahaya toko 124 rb · tiang listrik 65 rb · bentang kabel 61 rb · motor parkir 31 rb · lampu jalan 28 rb · gerobak 4.929 · spanduk 2.732 · gapura 1.636 · trotoar tambahan 1.546 · rambu 1.539 · zebra 838 · baliho 746 · mobil parkir 653 · tenda 520 · pos satpam 370 · halte 281 · lampu merah 259.

Objek ini **tidak dimuat sekaligus**. Hanya yang dekat pemain yang dibuat.

## Segitiga per distrik
"Seluruh distrik" = jumlah semua ubin distrik itu, bukan beban per frame. "Sesudah" = dasar + semua bangunan + semua properti.

| Distrik | Ubin | Segitiga SEBELUM | Segitiga SESUDAH (seluruh distrik) | per ubin sebelum → sesudah | Bangunan | Properti |
|---|---|---|---|---|---|---|
| Pinggiran | 900 | 121.698 | 10.325.782 | 135 → 11.473 | 200.838 | 1.499.622 |
| Klari | 39 | 60.098 | 2.267.462 | 1.540 → 58.140 | 89.702 | 114.228 |
| Cikampek | 37 | 51.512 | 1.915.402 | 1.392 → 51.767 | 75.498 | 94.222 |
| Karawang Kota | 18 | 93.348 | 1.553.810 | 5.186 → 86.322 | 65.490 | 63.376 |
| Kosambi-Dawuan | 38 | 23.622 | 1.580.402 | 621 → 41.589 | 59.659 | 95.000 |
| Tanjungpura | 31 | 40.080 | 1.211.902 | 1.292 → 39.093 | 47.355 | 70.101 |
| Galuh Mas | 17 | 29.834 | 1.016.894 | 1.754 → 59.817 | 40.382 | 48.368 |
| Telukjambe | 28 | 28.672 | 668.390 | 1.024 → 23.871 | 21.669 | 46.245 |

### Beban di sekitar pemain (yang penting untuk HP)
"Sebelum" = ubin lama dalam 450 m. "Sesudah" = dasar (450 m) + bangunan (340 m) + properti (150 m). Belum termasuk siluet jauh, mobil, dan bengkel.

| Posisi pemain | Sebelum (ubin aktif) | Sesudah: dasar | Sesudah: bangunan | Sesudah: properti+kilau | Draw call detail |
|---|---|---|---|---|---|
| TECHNOMART | 14.572 | 2.596 | 72.288 | 5.578 | 22 |
| FESTIVE WALK | 14.572 | 2.596 | 72.890 | 5.528 | 21 |
| RESINDA PARK MALL | 2.716 | 490 | 43.850 | 5.946 | 22 |
| ALUN-ALUN KARAWANG | 19.338 | 2.406 | 56.548 | 6.226 | 21 |
| STASIUN KARAWANG | 39.840 | 4.852 | 89.676 | 7.120 | 22 |
| MALL KARAWANG | 36.298 | 4.120 | 71.316 | 7.862 | 22 |
| LOTTE GROSIR | 10.896 | 1.530 | 25.512 | 4.230 | 19 |
| STASIUN CIKAMPEK | 9.334 | 2.022 | 69.098 | 4.398 | 22 |
| PASAR CIKAMPEK | 17.444 | 2.926 | 57.086 | 7.072 | 24 |
| MALL CIKAMPEK | 7.212 | 1.116 | 56.108 | 4.286 | 22 |
| KCP GALUH MAS | 14.572 | 2.596 | 70.910 | 5.528 | 21 |
| PASAR JOHAR | 42.810 | 6.200 | 81.398 | 6.250 | 21 |
| START Galuh Mas | 14.572 | 2.596 | 76.890 | 5.528 | 22 |

**Beban naik**: dari 3–43 ribu menjadi sekitar 35–100 ribu segitiga. Itu harga dari kota yang rapat. Draw call detail 19–24; total dunia saya **perkirakan** 50–70 dengan ubin dasar dan siluet (belum diukur di Unity).

## Ukuran
| Resources/Karawang (mentah) | Sebelum | Sesudah |
|---|---|---|
| ubin | 12,83 MB | 3,36 MB |
| lingkungan (jalan kecil, lahan, POI) | 0,00 MB | 3,87 MB |
| jauh.bytes | 0,00 MB | 0,71 MB |
| siluet.bytes | 0,55 MB | 0,07 MB |
| graf.bytes | 0,63 MB | 0,63 MB |
| tekstur | 0,85 MB | 2,37 MB |
| **Total** | **14,86 MB** | **11,01 MB** (atlas lama dihapus) |
Memori data tata 9 ubin kota padat: 8,6 MB (diukur di .NET, bukan di HP; belum termasuk mesh dan tekstur).

## Yang sudah dicek (di sandbox, bukan di Unity)
- **Kompilasi C#**: semua skrip di `Assets/Scripts` terhadap `UnityEngine.Modules 6000.7.1`: 0 error (1 warning lama di `CameraSwitchButton.cs`). UI dan URP memakai tiruan tipe. Basis asli juga 0 error dengan cara yang sama.
- **Shader**: 6 tahap (vertex + fragment, 3 shader) lolos kompilasi DXC dengan tiruan `Core.hlsl`.
- **Harness** (`tools/karawang2/uji`) menjalankan generator, fisika permukaan, dan `CarPhysics` asli:
  - 0 dari 600.553 tapak bangunan menimpa badan jalan (25 titik per tapak).
  - Perkerasan: 145.701 titik jalan besar di tanah (1 terdorong), 7.731 titik dek/ramp (2 terdorong), 20.951 sampel jalan kecil (3 terdorong).
  - Bot 52 sesi, 18,2 km, 87% di luar jalan besar: 0 jatuh tembus tanah, 0 masuk ke dalam gedung, 0 jebakan tanpa jalan keluar. Bot 7 kali berhenti karena setirnya acak; jalan keluarnya ada.
  - Keluar menyamping dari aspal: 377/400 lolos; sisanya tertahan benda terlihat.
  - Pagar dek flyover menahan 200/200. Tepi peta menahan.
- **Gambar di `bukti/`** dari renderer perangkat lunak yang meniru rumus shader. **Bukan screenshot Unity/HP**; warna, kabut, dan langit akan berbeda.
- Save: tidak ada perubahan pada kode atau format save. Bounty/polisi/kerusakan/modif body tidak disentuh.

## BELUM dites
- Build APK, Editor Unity, dan HP sama sekali: FPS, RAM, panas, hitching saat sel dibuat, waktu muat saat start.
- `Editor/MRKarawangImport.cs` tidak ikut dikompilasi.
- Rasa menyetir di tanah/rumput, suara/percikan tabrakan, bengkel drive-in → garasi → keluar, misi beacon, minimap, floating origin jarak jauh.

## Keterbatasan (jujur)
- Bentuk dan posisi bangunan **buatan generator**, bukan footprint asli. Nama toko fiktif. Baru "mirip suasana", bukan replika Karawang.
- Titik khas bisa bergeser dari titik OSM (0–100 m) supaya tidak menimpa jalan. Posisi KCP dan Pasar Johar di data lama juga perkiraan. Mall Karawang bisa muncul dua kali (titik khas + POI OSM).
- Tembus (tidak menahan): pohon, tiang, pagar, motor parkir, gerobak, tenda, spanduk, baliho, halte, gapura.
- Air tidak menahan, hanya sangat memperlambat; belum ada animasi tercebur.
- Kamera bisa memotong dinding saat mobil mepet gedung.
- Ada celah tipis tanpa bangunan di garis batas ubin 1 km; bangunan jauh bisa "muncul" di sekitar 340 m.
- Traffic tetap hanya di jalan besar.
- Enam titik di perkerasan masih mendorong mobil (angka di atas), contoh global (x, y, z): (-1683, 0, -2468), (5700, 3.8, -2174), (18657, 4.3, -9030).

## Uji HP yang disarankan
1. Start Galuh Mas, lihat FPS/RAM selama 5 menit.
2. Ngebut ke Pasar Johar / Stasiun (area terberat).
3. Masuk gang, lalu sawah, lalu tepi Citarum.
4. Naik flyover, coba tabrak pagarnya; lewat di bawahnya.
5. Bengkel drive-in masuk dan keluar.
6. Load save lama.

Kalau berat: kecilkan `RBangun` (340) dan `RDekat` (150) di `MRKarawangRinci.cs`.

## Daftar file
- Baru: `Scripts/Karawang/` — `MRKarawangRinci`, `MRKwAtlas`, `MRKwBangkit`, `MRKwData`, `MRKwMedan`, `MRKwMesh` (.cs); `Resources/MRShaders/MRKotaRinci`, `MRKotaKilau`; `Resources/Karawang/lingkungan/`, `jauh.bytes`, `tex/bangun|prop|kilau.png`.
- Diubah: `BootstrapKarawang.cs`, `MRKarawangDunia.cs`, `MRKarawangGraf.cs`, `DayLookFix.cs`, `MRKarawangImport.cs`, `MRKota.shader`, `ubin/*`, `siluet.bytes`, `tex/peta.png`. Selisih teks ada di `perubahan-file-lama.patch`.

Data peta © OpenStreetMap contributors, lisensi ODbL 1.0.
