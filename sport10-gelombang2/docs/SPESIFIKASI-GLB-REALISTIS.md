# Spesifikasi GLB Realistis Mobil Sport (sama persis remake 5 mobil sendiri)

## Sumbu, skala, origin
- Hidung mobil menghadap **+Z** (Unity), atas +Y, kanan +X.
- Skala **meter** asli sesuai dimensi katalog (±4% toleransi).
- Origin di **tanah, tengah wheelbase** (y=0 permukaan jalan, x=0 garis tengah,
  z=0 titik tengah antara as roda depan–belakang).
- Tanpa ground plane/quad alas. **Logo pabrikan dihapus**; nama tampil fiksi.
- **Bentuk harus dikenali sebagai mobil aslinya**: siluet, lampu, grille/intake,
  spoiler/wing, diffuser, knalpot, velg khas — lihat target detail per mobil.

## Node roda (wajib, nama persis)
- `WheelFrontL`, `WheelFrontR`, `WheelRearL`, `WheelRearR`
- Satu roda utuh per node (ban + velg + cakram/kaliper ikut node roda),
  bounds tiap node ≤1,4 m, poros roda sejajar sumbu X.
- Roda terpisah dari bodi supaya bisa berputar + belok di game.

## Material (nama persis)
`cat_bodi` (spion/gagang/detail kecil), `paint2` (aksen cat kedua),
`kaca` (terpisah, transparan/reflektif), `ban_mobil`, `velg`,
`lampu_depan` (emissive), `lampu_belakang` (emissive merah), `signal`,
`knalpot` (logam), `carbon`, `livery_sisi` (livery bodi penuh dari sheet).
Material lain bebas asal nama jelas (mis. `grille`, `interior`, `kaliper`).

## Livery bodi penuh
Livery sheet referensi diproyeksikan ke `livery_sisi` menutupi bodi utama,
persis pola remake kemarin. Ganti warna garasi tidak mengubah bodi utama
(sengaja, livery persis sheet). UV tidak tumpang tindih di area livery,
tulisan tidak terbalik.

## Dua versi per mobil
- **HD (yang dipasang)**: tidak low poly — kisaran hasil kemarin ±150–170k tris,
  tekstur **2048**. File: `hasil/project/Assets/Resources/MobilSport/<id>.glb`.
- **Mobile (cadangan)**: **44–52k tris**, tekstur **1024**.
  File: `mobil/<id>/glb/<id>_mobile.glb`; bila HD berat di HP, ganti nama
  jadi `<id>.glb` lalu timpa.

## Tekstur PBR
- Per mobil di `mobil/<id>/tekstur/`: `<id>_albedo`, `<id>_normal`,
  `<id>_metallic`, `<id>_roughness`, `<id>_livery` (bila tidak tertanam di GLB).
- Normal map untuk panel gap, tapak ban, grille, lekuk halus.
- Kompresi ASTC di Unity.

## Detail wajib realistis
Panel gap, rumah lampu + LED/lensa, grille/intake berongga, spion + kaca spion,
gagang pintu, wing/spoiler + diffuser, knalpot logam, velg + cakram + kaliper,
tapak ban, interior silhouette balik kaca, lekuk fender/kap, detail khas tiap
mobil (lihat README per mobil).
