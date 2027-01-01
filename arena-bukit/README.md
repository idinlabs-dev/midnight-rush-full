# Arena Bukit — Rute OpenStreetMap

## Rute terpilih
**Bukit Halimun — Cicadas ke Ciptagelar, Kab. Sukabumi, Jawa Barat**
Jalur kaki Gunung Halimun menuju dusun Ciptagelar.

- OSM way: `68360047` — https://www.openstreetmap.org/way/68360047
- Tag OSM asli: `highway=tertiary`, `surface=unpaved`, `source=GPS`
- Panjang: **8,86 km** (752 node OSM asli)
- Start: -6.8312371, 106.4507461 (dekat Cicadas, elevasi ±500 m)
- Finish: -6.7962459, 106.4892503 (dekat Ciptagelar, elevasi ±987 m)
- Elevasi tertinggi di rute: ±1.114 m
- Total naik ±706 m, total turun ±225 m (profil dihaluskan)
- Grade rata-rata absolut 10,5%, grade maks per 50 m 28,4%
- Tikungan: 3 hairpin (belok >100°) + 18 tikungan tajam (60–100°), dihitung per titik 50 m
- POI sekitar dari OSM: desa Cicadas, dusun Ciptagelar, Gunung Bodas, desa Sinargalih

Karakter buat game: sprint menanjak tanah hutan hujan, **bukan aspal** —
tanah becek habis hujan, lumpur, genangan, cipratan, kabut bukit.
Permukaan `unpaved` itu bukti OSM; becek/lumpur adalah arah visual game.

## File
- `rute-bukit-halimun.json` — ringkasan + 179 titik rute tiap 50 m
  (lat/lon, jarak, elevasi, grade %, belok °) + 752 koordinat OSM asli
- `osm-raw-way-68360047.json` — respons mentah Overpass API apa adanya

Elevasi: OpenTopoData `aster30m`, sampel tiap 50 m.
Data peta © OpenStreetMap contributors, lisensi ODbL — cantumkan atribusi di game.

## Kandidat lain yang dicek (data OSM asli, tidak dipilih)
1. Jalan Kertasari – Gunung Papandayan (way 238061441, `surface=ground`)
   8,41 km, 5 hairpin, 20 tikungan tajam, elevasi 1.676–1.796 m.
   Tikungan paling banyak, tapi tanjakannya landai (dataran tinggi).
2. Jalur timur laut Bromo, Sapih–Branggah (way 682851699, `surface=unpaved`)
   5,28 km, turun ±663 m, 3 hairpin. Ekstrem, tapi pasir vulkanik, bukan tanah becek.
3. Jalan Batur–Tieng–Panusupan, Dieng (way 558573703, `surface=unpaved`)
   6,74 km, turun ±505 m, cuma 1 hairpin. Kurang tikungan.
4. Jalan Sumumput – Cinawala, Sanggabuana Karawang (way 620538968, `surface=unpaved`, `smoothness=bad`)
   5,64 km, naik ±347 m, tanpa hairpin. Dekat Karawang, tapi lurus.
5. Jalur Ijen Palpakis–Kluncing (way 522312340, `surface=unpaved`)
   12,95 km, turun ±723 m. Terlalu panjang buat satu sprint.

## Catatan buat prompt berikutnya (objek detail + livery, segitiga sedikit)
- Jalan = ribbon mengikuti 179 titik rute, lebar ±6–7 m, tekstur tanah becek
  (livery lumpur/genangan di tekstur, bukan geometri) + normal map alur ban.
- Bukit/lereng = terrain low-poly dari profil elevasi, tekstur hutan basah.
- Pohon/batu/semak = instancing low-poly, detail dari tekstur/livery.
- Rumah dusun, gapura, papan nama Cicadas/Ciptagelar = objek sederhana
  bertekstur, jumlah sedikit di start/finish.
- Efek: cipratan lumpur, kabut, langit mendung habis hujan.
- Jangan bikin objek 3D dari data ini sebelum Idin suruh; file ini rute saja.
