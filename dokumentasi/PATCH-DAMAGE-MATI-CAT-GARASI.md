# Patch: fitur kerusakan dimatikan + cat garasi mobil baru

Perintah Idin 1 Jan 2027 06:33 WIB: hilangkan fitur mobil rusak, tabrakan
juga tidak rusak. Patch saja, TIDAK dibuild (build hanya atas perintah Idin).
Versi tetap 0.9.4 code37. Model museum tidak dikembalikan (folder Models
tetap kosong). Stripping shader tidak disentuh (m_StripUnusedVariants: 1).

## Kerusakan dimatikan total

- `MRDamageBodi.Aktif = false`: Nilai selalu Utuh, Benturan tidak pernah
  menaikkan kerusakan, Muat menolkan kerusakan lama di save, BiayaRepair 0,
  PengaliPerforma 1. Field save `damageArea`/`opsiPenaltiDamage` tetap ada
  supaya save lama aman.
- `MRDamageLanjut`: part swap, penalti performa, dan deformasi vertex mati.
- `BootstrapGerbangEDamage.Benturan`: tabrakan hanya getar; tidak ada
  pecahan, penyok, goresan, retak kaca, asap.
- `MRPartRig.Kerusakan` dan `TerapkanDamageLanjut`: tidak pernah memasang
  visual rusak (pertahanan bila ada pemanggil lain).
- Tab BODI di modif: "Bodi selalu utuh", tidak ada tombol PERBAIKI/biaya.
- Menu opsi penalti: "KERUSAKAN MOBIL: MATI", tidak bisa dihidupkan.
- Stat mobil: baris penalti damage dihapus.
- Data: damage.json biayaRepairPenuh 0, damage-cuaca.json deformasiAktif false.

## Cat garasi mobil baru

Penyebab lama: bodi mobil baru adalah tekstur material `livery` (material
`paint` hanya permukaan bawah/aksen), jadi warna garasi tidak mengubah bodi.

- `CarMaterials`: material `livery`/`livery_sisi` dikenali sebagai bodi;
  `CarLook.Livery` menerima geser hue + skala saturasi/terang relatif warna
  bawaan mobil (`CarPaintDef` per modelKey dari `Car.cs`). Pilihan = bawaan
  berarti warna sheet utuh; pilihan lain menggeser warna bodi sambil
  mempertahankan gradasi tekstur. Karbon/hitam/putih nyaris tidak berubah;
  logo/stiker berwarna ikut bergeser hue.
- Shader `MRCar`: properti `_HueGeser`, `_SatKali`, `_ValKali` (default
  0/1/1, material lain tidak terpengaruh).
- Validasi mobil baru menerima material `paint`/`livery` (bukan hanya
  `cat_bodi`).

## Verifikasi

Unity 6000.7.1f1 batchmode compile saja (lisensi Personal diaktifkan ulang
gratis setelah exit 198): exit 0, 0 error CS, shader MRCar terimpor tanpa
error. APK TIDAK dibuild. Belum dites di HP.
