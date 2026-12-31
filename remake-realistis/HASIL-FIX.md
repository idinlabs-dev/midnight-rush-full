# Hasil Remake 5 Mobil (mengikuti lembar referensi)

| Mobil | Tris HD | Tris mobile | P × L × T bounds (m, L termasuk spion) | GLB HD |
|---|---|---|---|---|
| KENCANA SAGA | 159,512 | 49,128 | 4.36 × 2.15 × 1.32 | 5.53 MB |
| BENTENG V8 | 167,594 | 51,918 | 4.9 × 2.29 × 1.38 | 5.9 MB |
| ARJUNA HYPER | 153,544 | 45,080 | 4.75 × 2.35 × 1.12 | 5.16 MB |
| RIMBA RALLY | 158,362 | 47,318 | 4.42 × 2.21 × 1.52 | 5.89 MB |
| SENJA DRIFT | 151,298 | 44,110 | 4.56 × 2.19 × 1.33 | 5.47 MB |

## Cara pasang
1. Versi HD (tekstur 2048) SUDAH ada di `hasil/project/Assets/Resources/MobilBaru/<id>.glb`.
   Salin `hasil/project/` menimpa project Unity utama, tunggu glTFast impor.
2. Kalau berat di HP: pakai `mobil/<id>/glb/<id>_mobile.glb` (tekstur 1024),
   ganti namanya jadi `<id>.glb` lalu timpa.

## Penting: warna cat pemain
Livery dari referensi ada di material `livery_sisi` (bodi penuh). `cat_bodi` hanya spion/gagang/scoop.
Jadi ganti warna di garasi TIDAK mengubah warna bodi utama; ini sengaja agar livery persis referensi.
Kalau mau bodi ikut warna pemain, kode game harus men-tint `livery_sisi` juga (livery ikut ter-tint).

## Catatan jujur
- Ini model 3D asli (GLB, PBR) yang dibuat skrip Blender; foto referensi diproyeksikan sebagai livery.
  Kemiripan tinggi, tapi bukan pahatan manual/scan: dari dekat ada bagian tekstur yang melar atau
  buram (sumber referensi beresolusi kecil), terutama peralihan samping-atas dan hidung/ekor.
- Tris HD di atas anjuran 30-60k (diminta tidak low poly); versi mobile sesuai anggaran.
- Logo pabrikan mobil dihapus (sesuai spesifikasi); stiker sponsor pada livery referensi dipertahankan.
- Belum dites di Unity / HP (tidak tersedia di lingkungan pembuatan). Lantai/lampu render tidak ikut GLB.
- Buat ulang: `python3 tools/generator/build.py <folder_refrensi> <out>` (butuh bpy 4.2, numpy, pillow).
