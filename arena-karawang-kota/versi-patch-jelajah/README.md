# Arena Karawang Kota (mode Jelajah)

- `jaringan-karawang-kota.json` — jalan motorway..tertiary (+link), bbox -6.435..-6.260 / 107.265..107.485, ditarik dari Overpass API. 1.292 way, 598,66 km.
- `statistik.json` — segitiga dan ukuran per ubin, daftar bengkel/safe house.
- Bangun ulang: lihat `tools/karawang/` (butuh jalan-mentah.json, poi.json, env.json dari Overpass; query ada di folder itu). `npm i @napi-rs/canvas dejavu-fonts-ttf`, lalu `node tekstur.mjs && node bangun.mjs . keluaran`.

Data (c) OpenStreetMap contributors, ODbL 1.0. https://www.openstreetmap.org/copyright
