# Midnight Rush — Backup Penuh

Backup seluruh projek Midnight Rush per 31 Desember 2026.
Repo pengembangan/patch tetap di `midnight-rush`; repo ini khusus backup penuh.

## Isi
24 bagian zip (`midnight-rush-full.z01` … `.z23` + `.zip`, total ±533 MB):
project/Assets (semua GLB mobil/arena/objek, tekstur, audio, shader, banner, ikon),
ProjectSettings, Packages, dokumentasi, roadmap, laporan patch, arsip patch,
source pengembangan, sound pack, referensi sheet, konsep, ekspektasi,
arena Cikampek objek 3D, koleksi assets-mobil, tools script, video gameplay.

## Restore
1. Unduh semua 24 bagian ke satu folder.
2. `unzip midnight-rush-full.zip`
3. Buka folder `project/` di Unity 6000.7.1f1 (Library dibuat ulang otomatis).
4. Keystore signing ada di Google Drive pemilik, folder "Midnight Rush Keystore"
   (sengaja tidak di GitHub). APK juga tidak di GitHub.

Detail daftar isi + yang tidak termasuk: `DAFTAR-ISI.txt`. Hash: `SHA256SUMS.txt`.
