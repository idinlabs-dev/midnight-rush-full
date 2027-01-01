# LAPORAN — Arena Raja #15 Raka & #14 Dimas

Basis: `idinlabs-dev/midnight-rush-full` commit `47cde20`. Patch saja, **tidak di-build, tidak dibuka di Unity, tidak dites di HP**.

## Cara pasang
1. Cadangkan project (atau commit dulu).
2. Ekstrak isi zip ke **root repo** (folder yang berisi `project/` dan `arena-raja/`), timpa file yang sama.
3. Buka `project/` di Unity 6000.7.1f1. Unity membuat file `.meta` untuk file baru (commit juga `.meta`-nya).
4. Cek Console: tidak boleh ada error merah. Lalu duel Raka dari layar Blacklist.

Kalau repo sudah berubah sejak commit di atas, jangan timpa file lama: pakai `PATCH-kode-lama.diff` (`git apply`), lalu salin folder/file baru.

## Yang dikerjakan
| | Raja #15 Raka — Grip | Raja #14 Dimas — Agresif |
|---|---|---|
| Nama arena | Sawah Cipondoh | Industri Suryacipta |
| arenaId | 6 | 7 |
| Panjang balap | 5.05 km | 4.54 km |
| Lebar aspal / lajur | 9 m / 2 | 14 m / 4 |
| Karakter | aspal basah mengkilap, banyak tikungan kampung, rumah genteng, warung "Bu Enok", mushola, sawah, saung, kelapa, gapura | senja merah, aspal penuh jejak rem, kerb merah-putih, barrier belang rapat, pabrik, kontainer berlivery, truk, lampu merah, tangki, cerobong |
| Rute | jalan OSM sekitar Desa Cipondoh (29 m dari node 1308639936) | jalan OSM dalam Kawasan Suryacipta (91 m dari titik way 415390634) |

- Rute diambil dari `arena-raja/osm-raw-*.json` di repo, dipilih lewat titik antara, lalu **tikungannya dihaluskan** supaya bisa dibalapkan. Bentuk jalan mengikuti OSM, tetapi tidak presisi survei. Arah satu-arah diabaikan.
- Bangunan, sawah, pabrik, nama PT, dan warung adalah **karangan** untuk suasana, bukan pemetaan bangunan asli.
- Duel dan rematch raja #15/#14 pindah ke arena masing-masing. Raja #13..#1 tetap di Cikampek-Purwakarta.
- Arena raja hanya untuk duel; tidak ditambahkan ke Pilih Arena.
- Banner WEB DEVELOPER: dipasang di start kedua arena lewat `StartBanner` yang sudah ada. Gambar aslinya tegak, rumus mesh-nya sudah benar; ditambah pemeriksaan log "tegak" dan "tidak tercermin". Nilai menghadap grid 0,98 (1 = tepat).
- Struktur raja 13..1: satu entri di `MRArenaRajaDaftar.cs` + satu entri (rute, tema) di `tools/buat_arena_raja.py`. Catatan jujur: data dan sambungan game tidak perlu diubah lagi, **tetapi tema visual baru tetap perlu fungsi prefab/atlas baru** di generator (sekarang baru ada `grip` dan `agresif`).

## Tidak diubah
- `rivals-penuh.json` dan `rivals.json` tidak disentuh: rate menang (91%, 84%, dst.), urutan duel 15→1, mobil, dan performa raja sama. Arena raja ditentukan di kode saat data dimuat.
- Bounty, polisi, kerusakan, modifikasi bodi: tidak disentuh, tetap mati.
- Skema save tidak diubah (`JumlahArena` tetap 6, tidak ada field baru). Arena 6/7 tidak pernah ditulis ke `arenaIndex`. PlayerPrefs `MR_ARENA` bisa berisi 6/7 sesudah duel; build lama memetakannya ke Cikampek.

## Segitiga (dihitung dari file mesh hasil generator)
Kasus terburuk di sepanjang rute, objek + jalan + tanah, **belum termasuk mobil, UI, dan efek**. Tanpa frustum culling, jadi yang benar-benar digambar biasanya lebih sedikit. DC = perkiraan draw call dunia, bukan hasil Frame Debugger.

| Kualitas | Raja #15 | Raja #14 |
|---|---|---|
| Rendah | 3.290 seg / 38 DC | 3.082 seg / 28 DC |
| Sedang | 4.042 seg / 50 DC | 3.790 seg / 33 DC |
| Tinggi | 4.900 seg / 63 DC | 4.512 seg / 41 DC |

Total seluruh objek LOD0 bila semuanya dimuat sekaligus: #15 36480 (2977 objek), #14 31666 (3755 objek).

Per objek (LOD0 / LOD1):

| Raja #15 | LOD0 | LOD1 |
|---|---|---|
| rumah_hijau | 34 | 12 |
| rumah_biru | 34 | 12 |
| rumah_krem | 34 | 12 |
| rumah_merah | 34 | 12 |
| warung | 24 | 14 |
| mushola | 56 | 28 |
| kelapa | 22 | 6 |
| pisang | 4 | 2 |
| padi | 6 | 2 |
| sawah | 2 | 2 |
| tiang | 16 | 2 |
| chevron | 20 | 2 |
| chevron_kiri | 20 | 2 |
| patok | 10 | 2 |
| pagar | 2 | 2 |
| saung | 46 | 14 |
| gapura | 24 | 24 |

| Raja #14 | LOD0 | LOD1 |
|---|---|---|
| pabrik_putih | 22 | 10 |
| pabrik_biru | 22 | 10 |
| pabrik_abu | 22 | 10 |
| kont_merah | 10 | 10 |
| kont_biru | 10 | 10 |
| kont_hijau | 10 | 10 |
| kont_oranye | 10 | 10 |
| truk_merah | 42 | 20 |
| truk_biru | 42 | 20 |
| barrier | 6 | 4 |
| lampu_jalan | 26 | 2 |
| lampu_merah | 46 | 46 |
| gantry | 24 | 24 |
| tangki | 50 | 18 |
| cerobong | 32 | 20 |
| pagar | 2 | 2 |
| chevron | 20 | 2 |
| chevron_kiri | 20 | 2 |
| kerucut | 8 | 2 |
| ban | 30 | 8 |
| pohon | 4 | 2 |

## Teknik ringan
- Detail dan livery ada di tekstur: satu atlas 1024×1024 per arena.
- Objek digabung per sektor 80 m, paling banyak 2 draw call per sektor (solid + alpha).
- Streaming: paling banyak 1 sektor dibangun/ganti LOD per frame; yang jauh dibuang. Radius 190/240/300 m menurut kualitas.
- Tanpa collider, tanpa bayangan real-time, tanpa normal map.
- Tekstur ASTC 6×6, maksimum 1024 (`MRArenaRajaImport.cs`). **Perkiraan** memori tekstur dengan mipmap ±1,3 MB per arena (hitungan, belum diukur di Profiler).

## Ukuran file (sumber, sebelum impor Unity)
| File | Ukuran |
|---|---|
| raja14/atlas.png | 395 KB |
| raja14/jalan.png | 474 KB |
| raja14/langit.png | 116 KB |
| raja14/layout.txt | 147 KB |
| raja14/prefabs.bytes | 49 KB |
| raja14/route.txt | 14 KB |
| raja14/tanah.png | 70 KB |
| raja15/atlas.png | 219 KB |
| raja15/jalan.png | 676 KB |
| raja15/langit.png | 110 KB |
| raja15/layout.txt | 115 KB |
| raja15/prefabs.bytes | 37 KB |
| raja15/route.txt | 16 KB |
| raja15/tanah.png | 105 KB |

Ukuran tambahan di APK belum diketahui karena tidak di-build.

## Daftar file
Baru: `Scripts/ArenaRaja/` (`MRArenaRajaDaftar`, `MRArenaRajaRute`, `MRArenaRajaDunia`, `BootstrapArenaRaja`), `Editor/MRArenaRajaImport.cs`, `Resources/ArenaRaja/`, `tools/`.

Diubah: `Arenas/ArenaDefs.cs`, `Arenas/ArenaBukitHalimun.cs`, `Arenas/StartBanner.cs`, `Game.cs`, `GerbangB/BootstrapGerbangB.cs`, `GerbangB/MRSaveV2.cs`, `GerbangD/MRRajaPenuh.cs`, `GerbangE/BootstrapGerbangE.cs`, `Graphics/DayLookFix.cs`.

## Sudah dicek
- Semua skrip runtime dikompilasi dengan Roslyn terhadap DLL referensi UnityEngine 6000.7.1: **0 error**. Catatan: UnityEngine.UI dari paket referensi 2020.3 dan tipe URP diganti stub, jadi ini bukan pengganti kompilasi Unity.
- Skrip Editor importer dikompilasi terpisah dengan stub UnityEditor: 0 error.
- Uji logika (`python3 tools/uji/jalankan.py project/Assets`), memakai `Spline`, `MRPembalapAI`, daftar raja, dan pembaca rute asli dengan shim matematika:

```
LULUS Raka -> arena 6, Dimas -> arena 7
LULUS Raja #1..#13 tetap Cikampek (4)
LULUS duel tidak dipetakan balik ke Cikampek
LULUS indeks arena save lama tetap dipetakan seperti dulu
LULUS arena Raja tidak bisa jadi pilihan bebas di save
LULUS arena Raja point-to-point
LULUS nama arena indeks 0..7
LULUS raja15_cipondoh: ada ruang di belakang grid (start 96 m)
LULUS raja15_cipondoh: sisa jalan sesudah finis 228 m (AI berhenti +160 m)
LULUS raja15_cipondoh: radius tikungan terkecil 6.8 m > setengah jalan+bahu
LULUS raja15_cipondoh: AI selesai 5055 m dalam 143.1 s (rata-rata 127 km/j)
LULUS raja14_suryacipta: ada ruang di belakang grid (start 81 m)
LULUS raja14_suryacipta: sisa jalan sesudah finis 229 m (AI berhenti +160 m)
LULUS raja14_suryacipta: radius tikungan terkecil 10.3 m > setengah jalan+bahu
LULUS raja14_suryacipta: AI selesai 4536 m dalam 103.7 s (rata-rata 157 km/j)
INFO  pembanding Cikampek: 5661 m dalam 106.8 s (rata-rata 191 km/j)
SEMUA LULUS
```

- Gambar di `pratinjau/` dibuat **perender perangkat lunak sendiri**, bukan tangkapan layar game. Bentuk dan tata letaknya sama, tetapi cahaya, kabut, pantulan basah, dan mobil akan terlihat berbeda di Unity (kotak biru/merah = penanda posisi mobil).

## Belum dites / risiko
1. Belum dibuka di Unity, belum di-build, belum dites di HP. FPS, RAM, waktu muat, dan draw call asli **belum diukur**.
2. **Rate menang 91% / 84% tidak diubah angkanya, tetapi belum dibuktikan di lintasan baru.** Trek baru lebih berliku: dalam uji AI sederhana (profil sama, tanpa rubber band), rata-rata Cipondoh 127 km/j, Suryacipta 157 km/j, Cikampek 191 km/j. Peluang menang nyata bisa bergeser. Perlu dimainkan.
3. Rute Cipondoh punya belokan tajam (radius terkecil ±7 m). Cek apakah AI dan pemain nyaman di sana.
4. Cuaca dinamis hanya berlaku di arena yang terdaftar di data cuaca, jadi duel #15/#14 tidak lagi ikut mode cuaca pilihan pemain.
5. Rekor waktu duel #15/#14 memakai kunci arena baru; rekor lama di Cikampek tetap tersimpan tetapi tidak dipakai sebagai pembanding.
6. Objek tidak punya collider; pembatasan mobil tetap lewat batas lebar jalan seperti arena lain.
7. Suara narator nama arena baru belum ada.

## Data peta
© OpenStreetMap contributors (ODbL). Atribusi ditambahkan ke teks kredit di game.
