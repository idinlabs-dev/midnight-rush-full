# Midnight Rush — DRAGON MARCH (hypercar eksklusif)

Plat: **21-07-98 / Idin Iskandar**

## Isi
| Berkas | Keterangan |
|---|---|
| `hasil/project/Assets/Resources/MobilSport/dragon_march.glb` | HD ±317 ribu segitiga, livery 4096 px |
| `mobil/dragon_march/glb/dragon_march_mobile.glb` | HP ±44 ribu segitiga, livery 1024 px |
| `mobil/dragon_march/preview/` | render Blender Cycles dari GLB HD |
| `mobil/dragon_march/referensi/` | lembar konsep acuan |
| `mobil/dragon_march/tekstur/` | plat nomor (livery 4096 tertanam di GLB HD) |
| `data/mobil-dragonmarch.json` | data katalog (angka stat masih usulan) |
| `docs/HASIL-CEK-GLB.txt` | hasil pemeriksaan GLB |
| `tools/` | skrip pembuat (bisa dibangun ulang) |

## Coba cepat di game (tanpa ubah kode)
1. Cadangkan `Assets/Resources/MobilSport`.
2. Salin `dragon_march.glb`, ganti nama jadi id mobil yang sudah ada,
   misalnya `veloce_huayra.glb`, lalu timpa yang lama.
3. Buka Unity, tunggu glTFast mengimpor, pilih mobil VELOCE HUAYRA.
   Nama dan statistik tetap milik mobil lama.
Kalau berat di HP, pakai berkas `_mobile.glb` dengan cara yang sama.

## Pasang sebagai mobil baru "DRAGON MARCH" (perlu ubah kode)
1. Salin folder `hasil/project/` menimpa project.
2. Tambahkan isi `data/mobil-dragonmarch.json` di akhir array `mobil` pada
   `Resources/MobilSport/mobil-sport.json`.
3. Di `Game.cs`, tambahkan `"DRAGON MARCH"` di akhir `CarNames` dan
   `"dragon_march"` di akhir `CarModelKeys`.
4. Cek juga bagian lain yang menganggap jumlah mobil tetap (save, harga,
   halaman Pilih Mobil, tes). Langkah 3–4 belum saya uji.

## Teknis
- Hidung +Z, atas +Y, meter, origin di tanah tengah wheelbase.
- Roda terpisah: `WheelFrontL`, `WheelFrontR`, `WheelRearL`, `WheelRearR`.
- Ukuran 5,11 × 2,23 (termasuk spion) × 1,11 m.
- `CarMaterials.cs` menimpa material menurut nama. Karena itu velg dinamai
  `pelek_hitam`/`pelek_merah` (bukan `velg`) dan LED taring `led_taring`
  (bukan `signal`), supaya tetap hitam/merah. `lampu_depan`, `lampu_belakang`,
  `kaca`, `ban_mobil`, `knalpot`, `cat_bodi` memang memakai material game.
- `cek-glb.py` lama akan melaporkan material `velg` tidak ada; itu disengaja.

## Bangun ulang
    pip install bpy==4.2.0 "numpy<2" "scipy<1.15" pillow     # Python 3.11
    cd tools/pipeline
    python3 build.py ../../keluaran
    python3 build.py --mobile ../../keluaran
    python3 render.py ../../keluaran/dragon_march.glb ../../keluaran 56 1.0
(Di Linux, bpy bisa "segfault" saat keluar setelah berkas selesai ditulis.)

## Batasan yang perlu diketahui
- Ini aset GLB PBR untuk Unity, bukan proyek Unreal Engine.
- Render preview memakai pencahayaan studio Blender; tampilan di game
  bergantung pada pencahayaan dan material Unity.
- Mirip lembar konsep, tetapi bukan salinan 100%: lekuk bodi, sirip, dan pola
  serpihan livery dibuat ulang oleh skrip.
- Belum dites di Unity maupun HP.
