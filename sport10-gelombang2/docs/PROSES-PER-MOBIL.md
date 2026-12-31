# Proses Per Mobil — Gelombang 1

Urut: VELOCE QUARANTA (F40) → TORO SVJ → ALBION SENNA → SENJA SUPRA MK4 →
SENJA RX-7 FD. Satu mobil tuntas + preview dicek sebelum lanjut jauh.

1. **Sheet referensi** — sheet semua sudut di `mobil/<id>/referensi/` +
   folder `refrensi` GitHub. Kunci dimensi katalog: P×L×T, wheelbase,
   ground clearance. Logo pabrikan dihapus, nama tampil fiksi.
2. **Model bodi** — siluet + proporsi dulu, cek samping/depan/atas terhadap
   dimensi dan sheet. Bentuk dikenali mobil aslinya.
3. **Detail khas** — sesuai `mobil/<id>/README.md`: wing/spoiler, lampu,
   intake, diffuser, knalpot, velg khas, interior silhouette, roda lengkap
   di node roda terpisah.
4. **PBR + livery** — albedo/normal/metallic/roughness; livery sheet di
   `livery_sisi` bodi penuh, tidak terbalik. Nama material persis spesifikasi.
5. **Dua versi** — HD (tekstur 2048, tidak low poly) + mobile
   (44–52k tris, tekstur 1024).
6. **Preview** — `<id>_hero.jpg` + `<id>_side.jpg` di `mobil/<id>/preview/`.
7. **Cek** — `python3 tools/cek-glb.py <file.glb>`: node roda, material,
   bounds vs dimensi, tris.
8. **Pasang** — HD ke `hasil/project/Assets/Resources/MobilSport/<id>.glb`
   nama sama persis, timpa project utama, tunggu glTFast impor.
   Mobile tetap di `mobil/<id>/glb/` sebagai cadangan.
9. **Tes HP** — showroom/garasi, Pilih Mobil, balapan (roda berputar/belok,
   tidak melayang), lawan AI, FPS terasa. Build sekalian pas Idin bilang gas.
10. Catat `statusRemake` di JSON + checklist.
