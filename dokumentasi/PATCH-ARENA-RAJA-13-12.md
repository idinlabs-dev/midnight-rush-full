# PATCH ARENA RAJA 13-12 — diterapkan, tidak dibuild

- Patch: `midnight-rush-arena-raja-13-12.zip` (arsip `arsip-patch/`, SHA identik dengan kiriman).
- `LAPORAN.md` di zip dibaca dulu. Basis patch commit `36faa75` (sebelum Jelajah foto); `PATCH-kode-lama.diff` nempel bersih (`git apply --check` exit 0) ke proyek sekarang, jadi Jelajah foto tidak mundur.
- `OPSIONAL/mobil-duel-sesuai-spek.diff` TIDAK diterapkan sesuai perintah: mobil raja tetap sesuai repo (Sinta Banteng V8, Bimo Stuttgart GT3 RS, Rimba Rally milik Dimas), hadiah/save aman.
- Isi: Raja #13 Sinta duel di Malam Malioboro (arenaId 8, 4,49 km, malam, ruko/andong/becak/lesehan/cermin cembung), Raja #12 Bimo di Sumbu Nusantara IKN (arenaId 9, 8,36 km, siang, Istana Garuda/Titik Nol/menara kaca/crane). Duel+rematch pindah ke arena sendiri; #11..#1 tetap Cikampek. Arena raja tidak masuk Pilih Arena. Banner WEB DEVELOPER lewat StartBanner sama.
- Kode bersama: shader `MRCkPbr` tambah `_Glow` (bawaan 0), `DayLookFix` arena malam `night=1`, `MRArenaRajaDunia` jarak pandang per arena + `_Glow`.
- Tidak mundur: arena #15 Cipondoh + #14 Suryacipta utuh, urutan duel 15→1, rate win persis tabel (#13 78%, #12 71%, #1 Mr. Idin 1%), bounty/polisi mati (`MRGerbangC.Aktif=false`), damage/modif body tetap mati, skema save tak berubah.
- Compile Unity 6000.7.1f1 batchmode: exit 0, 0 error CS, tidak ada shader error di log. Bukan build APK (tetap v0.9.6 code39), belum dites HP. Rate menang di lintasan baru belum terbukti (catatan LAPORAN patch).
- Backup 7 file lama di `backup-sebelum-arena-raja-13-12/`.
- Staging sinkron repo: `sinkron-repo-arena-raja-1312/zip-siap-upload/` siap upload browser ke `midnight-rush-full`.
