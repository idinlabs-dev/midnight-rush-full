# PATCH ARENA RAJA 11-10 — diterapkan, tidak dibuild

- Patch: `midnight-rush-arena-raja-11-10.zip`, `LAPORAN.md` dibaca dulu sebelum menerapkan.
- Basis patch commit `09e5646` (sebelum arena raja foto), jadi 4 file lama TIDAK ditimpa dari zip; dipakai `PATCH-kode-lama.diff` (`git apply --check` bersih) + file baru saja, sesuai petunjuk LAPORAN.
- `OPSIONAL/putri-267-kmj.diff` TIDAK diterapkan: kartu Putri tetap 251 km/j sesuai repo, tempo/mobil/hadiah/save tidak berubah.
- Isi: Raja #11 Rian duel di Senja Braga (arenaId 10, 3,28 km, Jalan Braga penuh sampai Alun-alun Bandung), Raja #10 Putri di Neon Losari (arenaId 11, 3,99 km, Pantai Losari Makassar). Duel+rematch pindah ke arena sendiri; #9..#1 tetap Cikampek.
- Tidak mundur: arena #15–#12 versi foto utuh (kilapJalan #15 0,6, kuatNyala #13 0,8 tetap), Jelajah Karawang foto tidak disentuh, urutan duel 15→1, rate win persis tabel (#11 63%, #10 55%, #1 Mr. Idin 1%), bounty/polisi mati (`MRGerbangC.Aktif=false`), damage/modif body tetap mati, skema save tak berubah.
- Compile Unity 6000.7.1f1 batchmode: exit 0, 0 error CS, tidak ada shader error (lisensi Personal sempat lepas exit 198, diaktifkan ulang gratis). Bukan build APK (tetap v0.9.6 code39), belum dites HP; rate menang di lintasan baru belum terbukti.
- Backup 4 file lama di `backup-sebelum-arena-raja-11-10/`, zip asli diarsip `arsip-patch/midnight-rush-arena-raja-11-10.zip` (SHA identik).
