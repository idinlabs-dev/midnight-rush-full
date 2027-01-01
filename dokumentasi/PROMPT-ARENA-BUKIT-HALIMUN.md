Kamu mengerjakan objek arena baru BUKIT HALIMUN untuk game mobile Midnight Rush (Unity, Android, HP RAM 4 GB).
Bahasa UI Bahasa Indonesia. Build hanya ketika Idin suruh build, kamu cukup patch + laporan.

RUTE NYATA OPENSTREETMAP:
- Cicadas ke Ciptagelar, Kab. Sukabumi, kaki Gunung Halimun
- OSM way 68360047, surface=unpaved: https://www.openstreetmap.org/way/68360047
- Panjang 8,86 km, start elevasi ±500 m, finish ±987 m, tertinggi ±1.114 m
- Total naik ±706 m, grade rata-rata 10,5%, maks 28,4%
- 3 hairpin + 18 tikungan tajam
- Data rute lengkap: arena-bukit/rute-bukit-halimun.json (179 titik tiap 50 m + 752 koordinat OSM asli)
- Repo publik: https://github.com/idinlabs-dev/midnight-rush-full

KARAKTER ARENA:
- Jalan BUKAN aspal: tanah becek habis hujan, lumpur, genangan air, bekas ban dalam
- Hutan hujan pegunungan: pohon rapat, kabut tipis, tebing tanah, jurang di sisi jalan
- Sprint menanjak satu arah start Cicadas finish Ciptagelar, bisa juga mode Jelajah
- Banner WEB DEVELOPER di start menghadap grid, tidak terbalik

PRINSIP OBJEK — DETAIL + LIVERY, SEGITIGA SEDIKIT:
- Segitiga untuk bentuk, tekstur untuk detail. Bentuk jalan/tanjakan/hairpin mengikuti data rute asli, tidak boleh diluruskan
- Detail lumpur, genangan, bekas ban, akar, batu, daun basah dipindah ke tekstur/livery, bukan segitiga
- Pohon dan semak pakai bidang tekstur silang, bukan model penuh
- Target ringan HP RAM 4 GB, LOD + streaming per segmen, tekstur ASTC
- Grip tanah becek lebih licin dari aspal Cikampek, mobil kotor lumpur selama balap

ATURAN:
- Arena lain sudah dihapus, sekarang hanya Cikampek + Bukit Halimun ini
- Atribusi ODbL OpenStreetMap dicatat di game
- Save lama jangan error, kerusakan mobil mati, modifikasi body tidak ada
- Laporan jujur: jumlah segitiga, ukuran file, yang sudah dicek, yang belum dites HP
- Hasil: patch zip + LAPORAN.md
