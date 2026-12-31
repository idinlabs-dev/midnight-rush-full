# Patch Museum Mobil — Midnight Rush (31 Des 2026)

Perintah Idin: 9 mobil pertama diarsipkan ke menu baru **Museum Mobil**,
terkunci, tidak bisa dipakai, tidak ada di Pilih Mobil. Mobil kembar
dikurangi supaya tidak ada bentuk dobel.

## 9 mobil pertama (indeks katalog 0–8, sekarang arsip)
0 VELOCE ROSSO (`veloce_rosso.glb`) • 1 BAVARIA GT (`bavaria_gt.glb`) •
2 STUTTGART S (`stuttgart_s.glb`) • 3 ALBION AERO (`albion_aero.glb`) •
4 TORO WEDGE (`toro_wedge.glb`) • 5 ALSACE ROYALE (`alsace_royale.glb`) •
6 STREET TUNER (`street_tuner.glb`) • 7 RALLY (`rally.glb`) •
8 DRIFT (`drift.glb`) — semua di `Assets/Resources/Models/`.

## Pasangan kembar yang dikurangi (bukti)
Di antara 9 GLB lama sendiri tidak ada geometri identik (hash posisi
primitif semua beda). Kembarannya adalah dengan mobil sport aktif:
model sumber yang sama persis, tercatat di `DAYLOOK-V0.3.0.md` (asal 9
mobil lama) dan `KREDIT-CC-BY-MOBIL-SPORT.md` (asal 28 sport):
- VELOCE ROSSO = VELOCE QUARANTA — Ferrari F40 by Black Snow (dua-duanya)
- ALBION AERO = ALBION F1 — McLaren F1 LM by No Limits (dua-duanya)
- TORO WEDGE = TORO STO — Lamborghini Huracán EVO by Galaxy Car Showroom (dua-duanya)
- BAVARIA GT = BAVARIA M4 CSL — BMW M4 Competition (RES1N vs SRT Performance)

Empat itu tidak dipajang di museum karena bentuknya masih hidup di
katalog aktif. **Fosil unik museum = 5**: STUTTGART S, ALSACE ROYALE,
STREET TUNER, RALLY, DRIFT.

## Hasil
- Menu utama ada tombol **MUSEUM MOBIL** → layar Museum: 5 kartu fosil
  (foto thumbnail dari model 3D aslinya, nama, sub, label
  "🔒 TERKUNCI / FOSIL PURBA • ARSIP"). Kartu tidak punya Button:
  tidak bisa dipilih/dibeli/dipakai. Hanya untuk dilihat.
- **Pilih Mobil = 33 mobil aktif** (5 mobil baru 9–13 + 28 sport 14–41),
  4 halaman. 9 mobil pertama tidak ada kartunya.
- Pool lawan AI, traffic, mobil Raja, dan polisi tidak lagi memakai
  9 mobil pertama; Raja/polisi yang dulu menunjuk mobil arsip memakai
  mobil aktif padanannya.
- Indeks katalog 42 mobil **tidak digeser** (save/ekonomi/data per-mobil
  tetap valid). Save lama yang mobil tersimpannya 0–8 dimigrasi saat
  dimuat ke padanan aktifnya: 0→14, 1→24, 2→22, 3→29, 4→20, 5→19,
  6→23, 7→12, 8→13. Pemain baru mulai dari KENCANA SAGA (9).
- 5 mobil baru buatan Idin (9–13) tidak disentuh sama sekali.
- GLB 9 mobil lama tetap di `Resources/Models/` (dipakai thumbnail
  museum + placeholder mobil baru/sport), tidak dihapus.

## Cara pasang
Patch ini **sudah terpasang** di `~/workspace/midnight-rush/project/`.
Zip ini arsip file yang berubah: timpa folder `project/` di zip ke
project yang sama (struktur path sama persis), lalu build seperti biasa.
Backup sebelum pasang: `~/workspace/midnight-rush/backup-sebelum-museum/`.

## Belum teruji
Belum dibuild APK dan belum dites Unity/HP (aturan no-QC Midnight Rush,
build menunggu gas Idin). Verifikasi ringan saja: kurung seimbang di
semua file berubah, IndeksAktif = 33 (9–41), semua target migrasi mobil
aktif, tidak ada kelas ganda, referensi MRMuseumMobil konsisten.
