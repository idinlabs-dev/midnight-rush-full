# Patch Remake Mobil Realistis — Diterapkan (belum dibuild)

Tanggal: 31 Desember 2026
Status: **terpasang di project, TIDAK dibuild, versi tetap v0.9.1 code 34.**
Build menunggu perintah Idin (semua patch belum dibuild dibuild sekalian).

## Sumber

- Patch: `midnight-rush-mobil-realistis-fix_0_zbie.zip`
  (20.798.662 byte, 52 file)
- Arsip: `arsip-patch/midnight-rush-mobil-realistis-fix.zip`
  (SHA-256 identik dengan file sumber; 20,8 MB, di bawah batas 25 MB,
  siap upload GitHub `mobilbaru/`)

## Yang dipasang

5 GLB HD (tekstur 2048) disalin ke
`project/Assets/Resources/MobilBaru/` dengan nama sama persis id yang
sudah terdaftar di menu/save (indeks 9–13), tanpa ubah kode/data:

| File | Byte | Tris HD | Node roda | Material wajib |
|---|---|---|---|---|
| `kencana_saga.glb` | 5.528.220 | 159.512 | lengkap | lengkap |
| `banteng_v8.glb` | 5.903.860 | 167.594 | lengkap | lengkap |
| `arjuna_hyper.glb` | 5.159.848 | 153.544 | lengkap | lengkap |
| `rimba_rally.glb` | 5.892.272 | 158.362 | lengkap | lengkap |
| `senja_drift.glb` | 5.471.144 | 151.298 | lengkap | lengkap |

Verifikasi memakai `tools/cek-glb.py` dari zip patch, dijalankan pada
file yang sudah terpasang di project: node `WheelFrontL/R` +
`WheelRearL/R` ada semua; material wajib `cat_bodi`, `kaca`,
`ban_mobil`, `velg`, `lampu_depan`, `lampu_belakang`, `livery_sisi`
ada semua. SHA-256 tiap GLB terpasang identik dengan isi zip.

GLB lama 5 mobil sudah dihapus sebelumnya atas perintah Idin
(cadangan di `backup-glb-lama-5/`), jadi tidak ada file lama tertinggal.

## Cadangan versi mobile

Disimpan di `remake-realistis/` bila versi HD berat di HP:

- `HASIL-FIX.md`
- `mobil/<id>/glb/<id>_mobile.glb` — 44.110–51.918 tris, tekstur 1024
  (kencana 2.076.984 B, banteng 2.212.208 B, arjuna 1.849.084 B,
  rimba 2.150.280 B, senja 1.957.884 B)
- `mobil/<id>/preview/*_hero.jpg` + `*_side.jpg` (10 gambar)

Versi mobile juga lolos `cek-glb.py` (node roda + material lengkap).
Kalau nanti dipakai: ganti nama jadi `<id>.glb`, timpa file HD.

## Catatan patch (dari HASIL-FIX.md)

- Livery referensi ada di material `livery_sisi` bodi penuh;
  `cat_bodi` hanya spion/gagang/scoop. Ganti warna di garasi tidak
  mengubah bodi utama — sengaja, persis referensi sheet.
- Logo pabrikan dihapus, stiker sponsor pada livery dipertahankan.
- Model dibuat skrip Blender, foto referensi diproyeksikan sebagai
  livery; dari dekat ada tekstur melar/buram di peralihan
  samping-atas dan hidung/ekor.
- Tris HD di atas anjuran 30–60k (diminta tidak low poly).
- Belum dites di Unity maupun HP.

## Keutuhan project

- Audio: 36 file utuh.
- Mobil sport elit: 28 GLB utuh.
- Museum Mobil: script utuh.
- Versi: tetap 0.9.1, AndroidBundleVersionCode 34. Tidak dibuild.

## Siap build

Patch remake realistis bergabung dengan patch belum dibuild lainnya
(mobil sport elit 28 + Museum Mobil). Build sekali saat Idin bilang gas;
vonis HP menentukan HD dipertahankan atau turun ke versi mobile.
