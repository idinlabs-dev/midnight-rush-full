# Patch Sport10 Gelombang 1 — Diterapkan, Belum Dibuild

31 Des 2026. Patch Idin `midnight-rush-sport10-gelombang1-fix_0_fpyh.zip`
(24.006.246 byte, 49 file), pengerjaan hampir 2 jam menurut Idin.
Project v0.9.1 code 34 + sport28 + Museum + remake 5 mobil.
**Tidak dibuild, versi tidak naik.**

## Terpasang (timpa nama sama, `Resources/MobilSport/`)

| Mobil | GLB HD | Tris |
|---|---|---|
| Lamborghini Revuelto (`toro_revuelto`) | 6.056.624 B | 192.644 |
| Ferrari SF90 (`veloce_sf90`) | 5.705.276 B | 178.336 |
| Bugatti Chiron (`alsace_chiron`) | 6.280.388 B | 189.638 |
| McLaren Senna (`albion_senna`) | 6.015.672 B | 180.676 |
| Porsche 911 GT3 RS (`stuttgart_gt3rs`) | 5.905.072 B | 181.138 |

SHA-256 file terpasang identik isi zip. GLB lama kelimanya dicadangkan di
`backup-sebelum-sport10-gelombang1/`.

## Verifikasi

`tools/cek-glb.py` pada file terpasang: node roda
`WheelFrontL/R` + `WheelRearL/R` lengkap, material wajib
(`cat_bodi/kaca/ban_mobil/velg/lampu_depan/lampu_belakang/livery_sisi`)
lengkap, kelimanya. Versi mobile juga lolos.
Dimensi menurut `HASIL-CEK-GLB.txt` patch (P×L×T, L termasuk spion).

## Cadangan mobile + preview

`~/workspace/midnight-rush/sport10-gelombang1/` — 27 file:
5 GLB mobile (46–51k tris, tekstur 1024), 15 preview
(hero/samping/belakang), 5 sheet referensi, `BACA-DULU-HASIL.md`,
`HASIL-CEK-GLB.txt`. Siap ditukar bila HD berat di HP.

## Arsip

`arsip-patch/midnight-rush-sport10-gelombang1-fix.zip`
24.006.246 byte, hash identik sumber, di bawah 25 MB siap GitHub `mobilbaru/`.

## Utuh / belum

- 28 GLB sport masih di project; 18 di luar final 10 dihapus menyusul
  perintah Idin, tidak dihapus sekarang.
- Remake 5 mobil, Museum, audio tidak disentuh.
- Belum dites Unity/HP. Catatan patch: livery proyeksi referensi,
  area peralihan bisa melar dari sangat dekat, kaca tidak tembus pandang,
  tinggi mobil bersayap bisa sedikit melebihi katalog, logo pabrikan
  dihapus/diganti nama fiktif.
- Gelombang 2 dikerjakan Idin berikutnya: Lamborghini Huracan STO,
  Mercedes-AMG One, Aston Martin Valkyrie, Koenigsegg Jesko, Pagani Huayra.
