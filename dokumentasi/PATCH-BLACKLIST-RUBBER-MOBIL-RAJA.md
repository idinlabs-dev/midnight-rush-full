# Patch Blacklist + Rubber Band + Mobil Raja Terkunci

Patch user `midnight-rush-blacklist-fix_0_q6rc.zip` (LAPORAN.md dibaca dulu,
basis repo lama commit 3d784a0) diterapkan gabung manual ke kondisi lokal.
**Tidak dibuild** (versi tetap 0.9.4 code37). Compile Unity 6000.7.1f1
batchmode: exit 0, 0 error CS (lisensi Personal sempat lepas exit 198,
diaktifkan ulang gratis). Belum dites HP.

## Penyesuaian dari patch basis lama
1. **Mr. Idin THE DRAGON = Raja PERTAMA yang dilawan (#15)**, pembuka
   Dragon March, bukan Raja #1 akhir. `MRSpekMobil.RankPembuka = 15`.
   Kesulitan pembuka adaptif mengikuti mobil pemain (laju min 227 km/j,
   97,5% top pemain, grip tikung 21,5) + rubber band 12%/14%.
   Raja lain digeser satu peringkat; Rara jadi Raja #1 final.
2. **Mobil raja yang sudah dibuang diganti mobil aktif unik** (GR Supra,
   M4 CSL, Taycan, F1, GT-R, SVJ tidak dipakai). Performa raja dihitung
   dari sistem kelas lokal `MRKelasMobil` (16 mobil), bukan CarStats lama.
   Tempo disesuaikan supaya urutan kesulitan naik; rasio menang tabel
   simulasi patch jadi acuan, bukan hasil simulasi ulang.
3. Bounty/polisi tetap dibuang (`MRGerbangC.Aktif = false`), arena
   Cikampek saja, garasi/showroom/kelas/menu lokal tidak ditimpa.
   GLB Dragon March lokal terbaru Idin (2.760.192 byte) dipertahankan,
   bukan versi patch.

## Rubber band + skill raja
- Lawan ketinggalan >15 m makin cepat bertahap, bonus penuh di 160 m;
  dekat pemain balik normal; unggul >50 m menahan gas, penuh 220 m.
  Naik 0,08/detik, turun 0,30/detik, tanpa teleport, bonus tikungan
  dibatasi +6%, batas mutlak top speed + 11 m/s.
- Balap biasa: lawan 87%/91%/95% kecepatan mobil pemain + rubber band
  +25%/−12%.
- Tiap raja skill sendiri: grip, agresif, hairpin, top speed, drift,
  tanah becek, start kilat. Raja #3–#1 level dewa upgrade mentok
  (tempo Laras 1,12 / Dewa 1,22 / Rara 1,30).
- Kartu Blacklist menampilkan keahlian + kesiapan mobil pemain
  (SIAP DUEL / PAS-PASAN / BELUM SANGGUP — upgrade dulu).

## Mobil raja tidak bisa dibeli (aturan baru Idin)
Satu mobil unik per raja, terkunci dari beli/pakai sampai rajanya
dikalahkan, sesudah itu terbuka permanen. Kencana Saga mobil awal pemain.

| Raja | Nama | Mobil terkunci |
|---|---|---|
| 15 | Mr. Idin THE DRAGON | DRAGON MARCH |
| 14 | Raka | SENJA DRIFT |
| 13 | Dimas | RIMBA RALLY |
| 12 | Sinta | BANTENG V8 |
| 11 | Bimo | STUTTGART GT3 RS |
| 10 | Rian | ARJUNA HYPER |
| 9 | Putri | TORO STO |
| 8 | Galih | VELOCE SF90 |
| 7 | Nadia | ALBION SENNA |
| 6 | Fajar | TORO REVUELTO |
| 5 | Kirana | STUTTGART AMG ONE |
| 4 | Yoga | VELOCE HUAYRA |
| 3 | Laras | ALBION VALKYRIE |
| 2 | Dewa | ALSACE CHIRON |
| 1 | Rara | ARJUNA JESKO |

- Satu pintu `MRMobilRaja` + `MREkonomi.SudahTerbuka/CobaBeli`:
  Pilih Mobil/Garasi/Showroom tombolnya "TANTANG RAJA #x", bukan BELI.
- Save lama aman: normalisasi menyinkronkan kunci dari progres raja,
  koin/upgrade/cat tidak disentuh; mobil terpilih yang terkunci jatuh
  ke Kencana Saga. Save yang mengalahkan Raka lama tetap harus
  mengalahkan Mr. Idin untuk Dragon March (`idinTerkalahkan` terpisah).
- Hasil duel + kartu Blacklist menyebut mobil yang terbuka permanen.

Backup file tertimpa: `backup-sebelum-blacklist-rubber/` (16 file).
Zip patch diarsipkan: `arsip-patch/midnight-rush-blacklist-fix.zip`.
