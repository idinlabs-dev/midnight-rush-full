# Arena Jelajah — Karawang Kota Utuh (OSM nyata)

Rute/jaringan nyata untuk mode Jelajah kota luas Midnight Rush:
Karawang kota + Galuh Mas + Telukjambe + jalan lingkar luar sampai Cikampek.
Belum ada objek 3D, belum build — ini data rute untuk prompt pengembangan berikutnya.

## Bukti data
- Sumber: OpenStreetMap via Overpass API, timestamp basis OSM `2027-01-01T00:18:11Z`
- Atribusi: © OpenStreetMap contributors, lisensi ODbL 1.0 — https://www.openstreetmap.org/copyright
- Query jalan: `highway=trunk|primary|secondary|tertiary` (+link) dalam bbox di bawah, `out geom`
- File mentah: `osm-raw-jalan-karawang-cikampek.json` (1.292 way), `osm-raw-poi-karawang-cikampek.json` (1.357 elemen)
- File olahan: `jaringan-karawang-kota.json` — ringkasan + titik penting + 1.292 way (id OSM, nama, kelas, panjang, node_ids, geometry lat/lon)

## Batas & luas
- Bbox: selatan -6.46, barat 107.22, utara -6.24, timur 107.50
- Ukuran batas: ±31,0 km (barat–timur) × ±24,5 km (utara–selatan) = ±759 km²
- Ini batas data, bukan berarti semua dimuat sekaligus: wajib distrik streaming (lihat bawah)

## Jaringan jalan (nyambung)
- Total panjang di dalam batas: **598,73 km** (way penuh termasuk potongan keluar batas: 668,57 km)
- Per kelas di dalam batas: tertiary 353,33 km, trunk 92,44 km, primary 82,71 km, secondary 64,39 km, link 5,86 km
- Konektivitas terverifikasi dari node bersama: 1.292 way = **1 komponen terhubung (100%)** — Karawang kota, Galuh Mas, Telukjambe, lingkar luar, sampai Cikampek satu jaringan, bukan jalan putus-putus

Koridor terpanjang (nama OSM asli):
1. Jalan Bypass Tanjungpura — 24,46 km
2. Jalan Jenderal Ahmad Yani — 20,95 km
3. Jalan Syeh Quro — 17,04 km
4. Jalan Raya Klari — 11,02 km
5. Jalan Raya Kosambi — 10,74 km
6. Jalan Lingkar Selatan Karawang — 9,44 km
7. Jalan Pasarjati — 8,11 km
8. Jalan Pangkal Perjuangan — 6,09 km

## Titik penting (koordinat OSM asli, detail di JSON)
- Galuh Mas: Karawang Central Plaza (-6.32761, 107.29290), TechnoMart, Festive Walk, Jalan Arteri Galuh Mas, Lapangan Galuh Mas
- Pusat kota: Alun-alun Karawang (-6.31024, 107.29317), Pasar Baru Karawang, Pasar Johar, Stasiun Karawang, Resinda Park Mall
- Flyover/jembatan: Flyover Tarumanagara, Fly Over Cikampek (-6.40840, 107.46250), Jembatan Haji Endang, Jembatan Siphon Cibeet
- Cikampek: Pasar Cikampek, Pos Polisi Pasar Cikampek
- Telukjambe: Telukjambe, Perumnas Bumi Telukjambe
- Mall terdata: 11; SPBU bernama: 33 — kandidat bengkel/safe house Jelajah tersebar di jaringan

## Catatan prompt objek berikutnya (detail + livery, segitiga sedikit)
1. Pecah distrik streaming: Galuh Mas/Telukjambe, Pusat Kota/Alun-alun, Lingkar Selatan/Bypass Tanjungpura, Klari–Kosambi, Cikampek. Muat per bagian, HP RAM 4 GB.
2. Segitiga untuk bentuk jalan/flyover/jembatan mengikuti geometry asli; detail ruko/gedung dipindah ke tekstur/livery, POI di atas jadi landmark.
3. Jalan tol Jakarta–Cikampek belum masuk jaringan utama (kelas motorway tidak diambil); putuskan di prompt: bisa dimasuki atau latar saja.
4. Banner WEB DEVELOPER tetap di titik start Jelajah/balap menghadap pemain, tidak terbalik.
5. Atribusi ODbL OpenStreetMap dicantumkan di game.
