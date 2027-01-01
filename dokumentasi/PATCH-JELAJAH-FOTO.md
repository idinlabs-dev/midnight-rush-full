# Patch Jelajah Karawang versi foto — diterapkan, tidak dibuild

Tanggal: 2 Jan 2027. Versi tetap v0.9.6 code39 (tidak dibuild, menunggu perintah build Idin).

## Sumber
- Zip Idin: `midnight-rush-jelajah-foto-fix_1_sxzc.zip` (22.686.386 byte isi, 43 file), diarsip `arsip-patch/midnight-rush-jelajah-foto-fix.zip`, SHA-256 identik.
- `PERBAIKAN-JELAJAH-FOTO.md` di dalam zip dibaca dulu sebelum menerapkan; salinannya di `dokumentasi/PERBAIKAN-JELAJAH-FOTO.md` pada staging repo.
- Cara pasang sesuai laporan: ekstrak ke root repo, timpa. Diterapkan begitu ke proyek lokal (42 file project/tools, PERBAIKAN md tidak ditaruh di root).

## Isi
- Hanya mode Jelajah Karawang: fasad toko/ruko/rumah/gedung/masjid/sekolah/mall/pasar/stasiun/gudang tekstur foto; aspal/paving/tanah/rumput/sawah/air/rel/trotoar foto; genteng/seng/dak; pohon/semak/motor/gerobak/pos satpam cutout foto; mobil parkir 3D mengikuti siluet (`MRKwFoto.cs` baru), tiang bulat, kubah halus, lis lantai, parapet, toren bulat, pohon 4 bidang; langit panorama foto; papan nama bingkai + sorot lampu; dinding/lantai/atap bengkel Jelajah foto (bengkel_bata/plester/beton/seng baru, hanya aktif di Jelajah lewat `teksturFoto`).
- Atlas bangun/prop naik 2048 -> 4096 (`MRKarawangImport.cs` importer v2, ASTC 6x6 Android). Tekstur baru: langit + 4 bengkel. GUID tekstur lama tidak berubah.
- Shader diubah: MRKota, MRKotaRinci, MRSky (panorama `_Pano` hanya dinyalakan di Jelajah Karawang, arena lain `_PanoOn=0`).
- Skrip penyusun atlas: `tools/karawang_foto/susun_foto.py`.
- Sumber gambar menurut laporan patch: AI fotorealistis (fasad/tanaman/kendaraan/gerobak/langit), ambientCG CC0 (aspal/tanah/genteng/seng/paving/beton/kayu/logam/bata/kerikil), Pexels (sawah/air).

## Tidak mundurkan
- Arena raja #15 Cipondoh + #14 Suryacipta utuh (patch tidak menyentuh ArenaRaja).
- Urutan duel 15,14,...,1 dan rate win tabel tidak disentuh.
- Bounty/polisi mati (`MRGerbangC.Aktif=false`), damage mati (`MRDamageBodi.Aktif=false`), modifikasi body tidak dihidupkan.
- Arena balap, fisika, tabrakan, data peta, save, model mobil pemain/traffic tidak diubah (sesuai laporan patch; diff file kode bersifat aditif).

## Verifikasi
- Compile Unity 6000.7.1f1 batchmode: exit 0, 0 error CS, tidak ada shader error di log (lisensi Personal sempat lepas exit 198, diaktifkan ulang gratis sebelum compile). Ini compile/import Editor, bukan build APK.
- Unity menormalkan 14 file `.meta` tekstur saat impor; staging repo memakai versi hasil impor itu.
- Belum dites HP. Menurut laporan patch: segitiga sekitar start naik kira-kira 57 rb -> 86 rb, memori tekstur atlas naik sekitar 4x; cek FPS di HP, kalau berat turunkan 4096 -> 2048 di `Assets/Editor/MRKarawangImport.cs`.
- Backup 29 file lama yang ditimpa di `backup-sebelum-jelajah-foto/` (lokal, tidak masuk repo).

## Staging repo
`sinkron-repo-jelajah-foto/zip-siap-upload/` — 3 zip terstruktur sesuai root repo `midnight-rush-full` (project + tools + dokumentasi + arsip-patch), terverifikasi identik proyek, tanpa keystore/APK/password/Library. Tinggal upload ke `_incoming-*` + workflow ekstrak timpa ke root seperti pola sebelumnya.
