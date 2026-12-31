# Midnight Rush — Remake Sport 10, Gelombang 1 (hasil)

5 mobil sesuai lembar `refrensi2`: TORO REVUELTO, VELOCE SF90, ALSACE CHIRON,
ALBION SENNA, STUTTGART GT3 RS.

## Cara pasang (tinggal timpa)
1. Cadangkan folder `Assets/Resources/MobilSport` di project Unity.
2. Salin isi `hasil/project/` menimpa project utama.
3. Tunggu glTFast mengimpor ulang, lalu cek showroom, garasi, balapan, lawan AI.
4. Kalau HD terasa berat di HP: ambil `mobil/<id>/glb/<id>_mobile.glb`,
   ganti nama jadi `<id>.glb`, timpa.

## Isi
- `hasil/project/Assets/Resources/MobilSport/<id>.glb` — HD (±176–193 ribu tris, tekstur 2048)
- `mobil/<id>/glb/<id>_mobile.glb` — mobile (±46–51 ribu tris, tekstur 1024)
- `mobil/<id>/preview/` — render Blender Cycles (hero, samping, belakang)
- `mobil/<id>/referensi/` — lembar referensi
- `tools/ekstrak-tekstur.py` — keluarkan albedo/normal/metallicRoughness/emissive ke `mobil/<id>/tekstur/`
- `tools/cek-glb.py`, `docs/HASIL-CEK-GLB.txt` — pemeriksaan
- `tools/pipeline/` — skrip pembuat (bisa dibangun ulang)

## Spesifikasi
Hidung +Z, atas +Y, meter, origin di tanah tengah wheelbase. Roda terpisah:
`WheelFrontL/R`, `WheelRearL/R`. Nama material mengikuti
`docs/SPESIFIKASI-GLB-REALISTIS.md`, plus `lampu_depan_led`,
`lampu_belakang_led`, `plat_nomor`, `kaliper`, `cakram`, `grille`,
`velg_bibir`, `tutup_velg`.

## Jujur soal batasannya
- Ini aset GLB PBR untuk Unity, BUKAN proyek Unreal Engine, dan belum setara
  model buatan studio. Bentuk bodi dibangun skrip dari siluet referensi, gambar
  referensi diproyeksikan sebagai livery.
- Dilihat sangat dekat, sebagian area peralihan (bumper, intake, lampu, atap)
  bisa tampak melar atau berbayang. Kilau dari gambar referensi ikut menempel.
- Kaca dibuat mengilap tetapi tidak tembus pandang (interior berasal dari gambar).
- Tinggi total mobil bersayap bisa sedikit melebihi angka katalog.
- Belum dites di Unity maupun HP. Tes dulu sebelum rilis.
- Logo dan tulisan pabrikan dihapus/diganti nama fiktif sesuai source. Bentuk
  desain mobil asli tetap bisa dilindungi pabrikannya; cek sebelum rilis komersial.
- Tekstur `tekstur/` tidak digandakan di ZIP agar unduhan ringan; jalankan
  `python3 tools/ekstrak-tekstur.py`.
