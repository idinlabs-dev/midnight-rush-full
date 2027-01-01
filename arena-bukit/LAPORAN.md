# LAPORAN — Arena BUKIT HALIMUN (Midnight Rush)

Basis patch: `idinlabs-dev/midnight-rush-full` commit `3d784a0`. Belum di-build (menunggu perintah Idin).
**Belum pernah dibuka di Unity dan belum dites di HP.**

## 0. Temuan penting di repo (baca dulu)

1. **Repo tidak bisa dikompilasi.** `GerbangC/MRPolisi.cs` baris 67 kehilangan `;` (titik komanya tertelan komentar). Sudah diperbaiki.
2. **`arena-bukit/rute-bukit-halimun.json` tidak ada di repo.** Saya buat ulang dari OSM (nama file dan isi sama: 179 titik + 752 koordinat). Kalau kamu punya file aslinya, angkanya bisa sedikit beda.
3. Repo masih memuat **5 arena**, **kerusakan mobil aktif**, dan **modifikasi bodi**. Ketiganya disesuaikan dengan aturanmu (lihat bagian 3).
4. Kalau salinan lokalmu sudah berbeda dari commit di atas (misalnya arena sudah kamu hapus sendiri), **jangan timpa buta**. Pakai file `.patch` dan cek konfliknya.

## 1. Data rute

Sumber: OSM way 68360047 (`highway=tertiary`, `surface=unpaved`), elevasi ASTER GDEM 30 m via opentopodata.

| | Hasil patch | Angka dari Idin |
|---|---|---|
| Panjang | 8,864 km | 8,86 km |
| Start / finish | 503 / 987 m | ±500 / ±987 m |
| Tertinggi | 1.110 m | ±1.114 m |
| Total naik (turun 228) | 712 m | ±706 m |
| Grade rata-rata / maks | 10,6% / 28,4% | 10,5% / 28,4% |
| Hairpin / tikungan tajam | 3 / 18 | 3 / 18 |

- Definisi: belok dalam 40 m; hairpin ≥150°, tajam 90–150°.
- Elevasi dihaluskan (gaussian sigma 64 m) karena data 30 m kasar. Penghalusan ini **dikalibrasi ke angkamu**, bukan hasil survei.
- Denah tidak diluruskan: penyimpangan maks dari polyline OSM 0,77 m.

**Yang bukan data asli:** lebar jalan 7,6 m (diperlebar untuk gameplay), sambungan lurus 80 m sebelum start dan 220 m setelah finish, lapangan datar di start/finish, bentuk tebing/jurang (arahnya dari elevasi ±35 m, ukurannya disederhanakan), semua pohon, genangan, dan gapura.

## 2. Isi arena

- Sprint satu arah Cicadas → Ciptagelar, 3 lawan. Tombol **JELAJAH** di menu = Jelajah Halimun (bebas dua arah, tanpa lawan/finis, tampil mdpl).
- Jalan tanah becek: lumpur, bekas ban, genangan, batu, akar, daun basah semuanya di tekstur.
- Tebing tanah, jurang, pohon/pakis/bambu/semak/sulur sebagai bidang silang, kabut, punggung bukit di kejauhan.
- Banner WEB DEVELOPER (`banner_idin`, sistem `StartBanner` yang sudah ada) di lapangan start menghadap grid. Arah UV sudah dicek dari kode.
- Fisika (Cikampek tetap 1,0): grip 0,55; genangan 0,40; traksi 0,80; rem 0,66; kecepatan puncak 0,74; gravitasi tanjakan. Angka awal, **wajib dituning di HP**.
- Mobil kotor lumpur bertahap + cipratan dari belakang. Tanpa segitiga tambahan di bodi.
- LOD 2 tingkat + streaming per segmen 120 m. Maksimal satu mesh baru per frame.
- Atribusi ODbL di layar Pilih Arena dan di kredit.

## 3. Aturan

- **Arena:** hanya Cikampek + Bukit Halimun yang bisa dipilih. Indeks lama dipetakan: 0/1 → Cikampek, 2/3 → Bukit (save, Raja, Sprint/Time Trial, kelas).
- **Save lama:** `arenaIndex` lama dipetakan otomatis, `menangPertama` diperpanjang ke 6 slot. Tidak ada data yang dihapus.
- **Kerusakan:** mati (benturan hanya getar/suara). **Modifikasi bodi:** bumper, kap, skirt, spoiler, diffuser, body kit tidak ditampilkan, tidak dijual di daftar, dan tidak memberi bonus. Velg, cat, stiker, tuning tetap ada. Saklar: `Scripts/MRAturan.cs`.

## 4. Segitiga dan ukuran (dihitung dari file hasil)

| | Jumlah |
|---|---|
| Segitiga seluruh peta LOD0 / LOD1 | 294.258 / 61.730 |
| — daun / tanah / tebing / kayu / jalan / papan | 222.602 / 37.828 / 12.932 / 10.618 / 10.232 / 46 |
| Segitiga aktif, kualitas sedang (rata / maks) | 14.713 / 24.634 |
| Kualitas rendah / tinggi (maks) | 18.978 / 29.970 |
| Segmen LOD0 terbesar | 4.194 |
| Draw call arena, sedang (rata / maks, sebelum culling) | ±34 / 54 |
| Punggung bukit jauh | 96 segitiga |
| Data mesh (76 file) | 10,4 MB |
| Tekstur di memori GPU, ASTC 6x6 + mip (perhitungan) | ±4,6 MB |
| Folder `Resources/ArenaBukit` | ±17 MB di disk (APK akan lebih kecil karena kompresi) |

Segitiga "aktif" = yang dimuat di radius LOD, sebelum frustum culling. Belum termasuk mobil, banner, dan UI.

## 5. Yang SUDAH dicek

- Semua C# di `Assets/Scripts` lolos compile terhadap `UnityEngine.Modules` **6000.7.1**. Catatan: URP memakai stub buatan saya, dan uGUI memakai versi 1.0.0 dengan 3 fungsi internal dikosongkan.
- `MRBukit.shader` dan `MRCar.shader` lolos compile HLSL (DXC), Linear dan Gamma, dengan fungsi URP di-stub.
- Simulasi memakai kode asli `Spline`, `CarPhysics`, parser rute dan segmen: bot menyelesaikan 8,9 km (dua tingkat mobil), finish di 987 mdpl, tanpa lompatan indeks di hairpin, selisih jalur vs mesh maks 0,27 m.
- 76 file segmen terbaca; build ulang aset identik byte demi byte.
- Pratinjau di `arena-bukit/pratinjau/` dibuat **perender buatan sendiri, bukan tangkapan Unity**.

## 6. Yang BELUM dicek

- Import Unity, build APK, jalan di HP (FPS, RAM, panas, waktu muat).
- Tampilan shader di GPU HP, efek lumpur di mobil, partikel cipratan, banner di engine.
- Tata letak UI (2 kartu arena, teks kredit yang bertambah panjang).
- Load save lama secara nyata.
- `Editor/MRBukitImport.cs` dan perubahan `Editor/FlowTest.cs` (UnityEditor tidak tersedia di sini). `FlowTest` dan `QcBot` belum dijalankan.

## 7. Keterbatasan dan risiko

- **Risiko performa utama:** overdraw daun alpha-test, bukan segitiga. Kalau patah-patah, kurangi kerapatan di `tools/buat_bukit_halimun.py` (tabel `rows`).
- **Durasi sprint panjang:** bot simulasi butuh ±9–10 menit (rata ±57 km/j). Kalau terlalu lama, naikkan `LajuMaks` / grip di `ArenaBukitHalimun.cs`.
- Jelajah Halimun **tanpa bengkel, traffic, dan polisi**. Akses jelajah distrik lama dari menu hilang.
- Kode/aset arena lama **belum dihapus** (hanya tidak bisa dipilih), jadi APK tidak mengecil. Jelajah distrik lama masih dipakai jalur kontrak polisi/endgame.
- Target waktu kelas di Bukit dikali 1,7 (perkiraan, belum diuji).
- Di batas LOD (≥140 m, dalam kabut) bisa muncul celah tipis. Pohon tidak punya collider; batas jalan = dinding tak terlihat seperti arena lain.

## 8. Urutan tes yang disarankan di HP

1. Buka proyek di Unity 6000.7.1f1, pastikan Console tanpa error.
2. Buka save lama → menu → Pilih Arena (2 kartu).
3. Sprint Bukit: banner, grid, grip, tiga hairpin (±2,2 / 6,1 / 8,4 km), finish.
4. Jelajah: putar balik, ujung jalan.
5. Cikampek: pastikan rasa mengemudi tidak berubah dan mobil bersih.
6. Ukur FPS dan RAM di HP 4 GB pada kualitas rendah dan sedang.

## Lisensi

- Peta © OpenStreetMap contributors, ODbL 1.0.
- Elevasi: ASTER GDEM (NASA/METI).
- Tekstur dasar: Poly Haven (CC0). Daun dan papan digambar oleh skrip di `tools/`.
