# Patch Raja Idin Nomor 1 — Midnight Rush

**Tidak dibuild.** Versi proyek tetap 0.9.5 code38.

## Koreksi
Mr. Idin THE DRAGON sekarang **Raja #1 terkuat level dewa** dan **pertama diduel**. Kalahkan dia, Dragon March terbuka permanen. Sesudah itu Raja #2 sampai #15 terbuka berurutan.

Tabel rasio menang pemain dipakai persis, tidak digeser/ditukar:

| Rank | Raja | Rasio menang pemain |
|---:|---|---:|
| 15 | Raka | 91% |
| 14 | Dimas | 84% |
| 13 | Sinta | 78% |
| 12 | Bimo | 71% |
| 11 | Rian | 63% |
| 10 | Putri | 55% |
| 9 | Galih | 51% |
| 8 | Nadia | 43% |
| 7 | Fajar | 36% |
| 6 | Kirana | 30% |
| 5 | Yoga | 21% |
| 4 | Laras | 15% |
| 3 | Dewa | 9% |
| 2 | Rara | 5% |
| 1 | Mr. Idin THE DRAGON | 1% |

Rasio disimpan sebagai `rasioMenang` di data rival dan divalidasi terhadap tabel tetap di kode; kalau data berubah dari tabel, papan Blacklist menolak data itu.

## Kekuatan Mr. Idin
- Dragon March upgrade maksimum semua bagian (mesin/ban/rem/nitro/turbo level 3).
- Tempo 1,35, rubber band kejar 28% / tunggu 2%, skill AI tertinggi 1,110.
- AI bos tidak lagi mengikuti kecepatan pemain: top speed Dragon March maksimum 420 km/j, akselerasi 27, grip tikungan tertinggi.
- Hadiah 200.000 koin.
- Kartu Blacklist menampilkan rasio menang pemain dan peringatan Raja #1 terkuat level dewa.

## Urutan dan mobil raja
- Awal: hanya #1 Mr. Idin terbuka; #2 terkunci sampai #1 kalah, lalu #3 sampai #15 berurutan.
- Mobil tiap raja tetap tidak bisa dibeli dan terbuka permanen sesudah rajanya kalah.
- Peta mobil mengikuti identitas raja: #1 Dragon March, #2 Arjuna Jesko, #3 Alsace Chiron, #4 Albion Valkyrie, #5 Veloce Huayra, #6 Stuttgart AMG One, #7 Toro Revuelto, #8 Albion Senna, #9 Veloce SF90, #10 Toro STO, #11 Arjuna Hyper, #12 Stuttgart GT3 RS, #13 Banteng V8, #14 Rimba Rally, #15 Senja Drift.
- Endgame/tantangan kelas sekarang terbuka sesudah semua Raja tumbang, bukan sesudah #1.

## Save lama
Save naik v7 ke v8 khusus migrasi penomoran. Progres dan rematch dirotasi mengikuti identitas raja (Mr. Idin lama #15 menjadi #1, Raka lama #14 menjadi #15, dan seterusnya), jadi mobil/progres yang sudah terbuka tidak tertukar. Koin, upgrade, dan cat tidak disentuh.

## Verifikasi
- Unity 6000.7.1f1 batchmode compile: exit 0, 0 error CS. Lisensi Personal sempat lepas (exit 198), diaktifkan ulang gratis sebelum compile.
- Cek data otomatis: tabel rank/nama/rasio persis, urutan buka #1→#2→…→#15, migrasi save mengikuti identitas.
- Belum dites HP karena belum build. Rasio adalah target tabel simulasi patch, bukan hasil tes manusia di HP.
- Backup file sebelum patch: `backup-sebelum-raja-idin-nomor1/`.
