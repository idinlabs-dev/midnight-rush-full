# LAPORAN — Arena Raja #13 Sinta (Malioboro) & #12 Bimo (IKN)

Basis: `idinlabs-dev/midnight-rush-full` commit `36faa75`.
**Patch saja: tidak di-build, tidak dibuka di Unity, tidak dites di HP.**

## BACA DULU — data mobil di permintaan berbeda dengan repo

| | Diminta | Data repo saat ini |
|---|---|---|
| Raja #13 Sinta | Rimba Rally, 229 km/j | Banteng V8 (Rimba Rally milik Raja #14 Dimas) |
| Raja #12 Bimo | Bavaria M4 CSL, 254 km/j | Stuttgart GT3 RS |

- **Patch utama tidak mengubah mobil.** Setiap raja punya satu mobil unik yang jadi hadiah. Memindah kepemilikan akan mengubah hadiah Dimas dan kunci mobil pada save lama.
- 229 dan 254 cocok dengan hitungan mobil yang kamu sebut **sebelum dikali `tempo`** (Rimba Rally + mesin Lv1 = 229,1; M4 CSL stok = 253,6). Angka di kartu Blacklist dikali `tempo` raja.
- Kalau memang mau raja **mengendarai** mobil itu saat duel, terapkan `OPSIONAL/mobil-duel-sesuai-spek.diff` sesudah patch utama: `git apply OPSIONAL/mobil-duel-sesuai-spek.diff`. Mobil hadiah, kunci, dan save tetap sama.
- Akibat patch opsional (angka kartu): Sinta **215 → 183 km/j** (jauh lebih pelan, rate menang nyata kemungkinan naik), Bimo 220 → 223 km/j. Karena itu tidak saya jadikan bawaan. Nama mobil hadiah di kartu tetap Banteng V8 / GT3 RS.

## Cara pasang
1. Commit atau cadangkan project.
2. Ekstrak zip ke **root repo** (folder berisi `project/`), timpa file yang sama.
   Kalau repo sudah berubah sejak `36faa75`: jangan timpa; salin folder/file baru lalu `git apply PATCH-kode-lama.diff`.
3. Buka `project/` di Unity 6000.7.1f1. Unity membuat `.meta` untuk file baru (commit juga).
4. Console tidak boleh ada error merah. Lalu duel Sinta dan Bimo dari layar Blacklist.

## Yang dikerjakan
| | #13 Sinta — Hairpin | #12 Bimo — Top speed |
|---|---|---|
| Nama arena / arenaId | Malam Malioboro / 8 | Sumbu Nusantara / 9 |
| Panjang balap | 4,49 km | 8,36 km |
| Lebar aspal / lajur | 10 m / 2 | 16 m / 4 |
| Suasana | malam, lampu dan etalase menyala | siang cerah, hutan tropis |
| Isi | ruko berlivery toko, lampu jalan, andong, becak, lesehan, lampion, cermin cembung, tugu, gapura, chevron | Istana Garuda, Titik Nol, menara kaca hijau, crane, guardrail, lampu surya, bendera, gantry, papan jarak, pohon menjulang, tebing tanah merah |
| Rute | mulai di Jalan Malioboro (way 357658484) ke selatan, lalu berbelok-balik lewat jalan sekitarnya | mulai ±50 m dari node 9442672492, lalu poros lebar ke barat daya |

- Rute dari `arena-raja/osm-raw-*.json`. **Dihaluskan**, jadi bukan presisi survei (IKN lebih kuat, sekitar puluhan meter di tikungan). Arah satu-arah dan aturan jam Malioboro diabaikan.
- Bangunan, nama toko, dan penempatan objek adalah **karangan**. Istana Garuda hanya bentuk sederhana, tidak di posisi aslinya.
- Duel dan rematch #13/#12 pindah ke arena sendiri. Raja #11..#1 tetap di Cikampek-Purwakarta. Arena raja tidak masuk Pilih Arena.
- Banner WEB DEVELOPER dipasang lewat `StartBanner` yang sama. Nilai menghadap grid 0,98 (#13) dan 0,97 (#12), 1 = tepat; dihitung di pratinjau dengan rumus yang sama, bukan dilihat di Unity.
- Data per raja: satu entri di `MRArenaRajaDaftar.cs` + satu entri di `tools/buat_arena_raja.py`. Tema visual baru ada di `tools/tema_13_12.py`.

## Perubahan pada kode bersama (perlu diperhatikan)
- `MRShaders/MRCkPbr.shader`: tambah properti `_Glow` (cahaya sendiri untuk lampu/etalase). Bawaannya 0, jadi material Cikampek seharusnya tidak berubah. **Shader belum dikompilasi**; cek arena Cikampek dan Raja di Unity.
- `Graphics/DayLookFix.cs`: arena bertanda `malam` memakai `night = 1`.
- `MRArenaRajaDunia.cs`: pengali jarak pandang per arena dan pemasangan `_Glow`.

## Tidak diubah
Rate menang (78% / 71%), urutan duel 15→1, `rivals-penuh.json`, skema save, bounty/polisi/kerusakan/modifikasi bodi (tetap mati). Aset arena #15 dan #14 sama byte demi byte sesudah generator dijalankan ulang.

## Segitiga
Kasus terburuk sepanjang rute: objek + jalan + tanah, **tanpa mobil, UI, efek**, tanpa frustum culling. DC = perkiraan draw call dunia, bukan Frame Debugger.

| Kualitas | #13 | #12 |
|---|---|---|
| Rendah | 6.398 seg / 36 DC | 2.608 seg / 36 DC |
| Sedang | 9.116 seg / 46 DC | 3.584 seg / 46 DC |
| Tinggi | 12.378 seg / 61 DC | 4.796 seg / 65 DC |

Seluruh objek LOD0 bila dimuat sekaligus: #13 51.640 (2.585 objek), #12 66.316 (5.417 objek).
#13 lebih berat daripada #15/#14 (maks ±4.900) karena ruko rapat dan rute berkelok.

Per objek (LOD0 / LOD1):

| #13 | LOD0 | LOD1 | #12 | LOD0 | LOD1 |
|---|---|---|---|---|---|
| ruko (4 livery) | 18 | 12 | hutan | 4 | 2 |
| lampu_malio | 26 | 12 | emergen | 4 | 2 |
| andong | 4 | 2 | tebing | 4 | 4 |
| becak | 4 | 2 | menara (2) | 20 | 10 |
| lesehan | 48 | 6 | rel | 18 | 2 |
| pohon | 4 | 2 | lampu_surya | 20 | 2 |
| tugu | 26 | 26 | bendera | 4 | 4 |
| chevron (2 arah) | 20 | 2 | crane | 24 | 22 |
| cermin | 10 | 2 | garuda | 80 | 22 |
| lampion | 2 | 2 | titik_nol | 34 | 25 |
| gapura | 24 | 24 | gantry | 24 | 24 |
| | | | papan jarak, chevron | 10–20 | 2 |

## Teknik ringan
Satu atlas 1024×1024 per arena; maks 2 draw call per sektor 80 m; streaming 1 sektor per frame; radius 190/240/300 m (#13 dikali 0,82); LOD; tanpa collider, bayangan real-time, atau normal map; ASTC 6×6 maks 1024 lewat `MRArenaRajaImport.cs` yang sudah ada. Memori tekstur **perkiraan** ±1,3 MB per arena, belum diukur.

## Ukuran file sumber (sebelum impor Unity)
| File | raja13 | raja12 |
|---|---|---|
| atlas.png | 127 KB | 144 KB |
| jalan.png | 509 KB | 405 KB |
| langit.png | 7 KB | 88 KB |
| layout.txt | 112 KB | 213 KB |
| prefabs.bytes | 28 KB | 33 KB |
| route.txt | 14 KB | 28 KB |
| tanah.png | 65 KB | 93 KB |
| **Total** | **861 KB** | **1.003 KB** |

Tambahan ukuran APK belum diketahui.

## Sudah dicek
- `python3 tools/uji-arena-raja/jalankan.py project/Assets <dotnet>` (.NET 8): **semua lulus**, termasuk arena 8/9, save, radius tikungan (#13 6,5 m, #12 23,9 m), jalan tidak berimpit, AI sampai finis.
- `MRArenaRajaDunia`, `MRArenaRajaDaftar`, `MRArenaRajaRute` dikompilasi dengan DLL referensi UnityEngine **2021.3.33** + stub kecil: 0 error. Bukan pengganti kompilasi Unity 6000.7.1.
- `DayLookFix`: hanya dibandingkan daftar error kompilasi seluruh skrip sebelum/sesudah (sama), tetapi kompilasi penuh itu gagal karena paket UI/URP tidak ada, jadi **bukan bukti**.
- Gambar `arena-raja/pratinjau/` dari **perender buatan sendiri**, bukan tangkapan layar game.

## Belum dites / risiko
1. FPS, RAM, waktu muat, draw call asli di HP: belum diukur.
2. Tampilan malam (#13), cahaya `_Glow`, kabut: belum dilihat di Unity; mungkin perlu disetel.
3. **Rate menang belum dibuktikan di lintasan baru.** Uji AI sederhana (profil sama untuk semua rute, tanpa rubber band): Malioboro 126 km/j (128 s), IKN 188 km/j (160 s), Cikampek 191 km/j.
4. IKN: ±2 km pertama berkelok, baru sesudahnya lurus panjang. Duelnya juga lebih lama dari arena lain.
5. Malioboro: tikungan 90° beruntun; cek kenyamanan kendali dan AI.
6. IKN membentang ±6 km: cek getaran tekstur tanah atau objek di ujung rute pada HP.
7. Objek tanpa collider; cuaca pilihan pemain tidak berlaku di arena raja (sama seperti #15/#14); narator nama arena belum ada.

## Data peta
© OpenStreetMap contributors (ODbL). Atribusi di kredit game sudah ada sejak arena #15/#14.
