# PATCH ARENA RAJA #15 CIPONDOH + #14 SURYACIPTA — DITERAPKAN, TIDAK DIBUILD

Tanggal: 1 Jan 2027 malam. Versi tetap v0.9.6 code39 (build hanya atas perintah Idin).

## Sumber
- Zip Idin: `midnight-rush-arena-raja-patch_0_jtrd.zip` (2,7 MB, 59 file), arsip di `arsip-patch/midnight-rush-arena-raja-patch.zip`.
- `LAPORAN.md` di dalam zip dibaca dulu sebelum menerapkan (aturan patch Idin).
- Basis patch commit `47cde20`; diff 9 file lama di `PATCH-kode-lama.diff` cocok persis dengan proyek lokal, jadi timpa aman tanpa mundurkan patch urutan Blacklist 15→1.

## Isi
1. Raja #15 Raka — arena Sawah Cipondoh (arenaId 6), rute OSM Desa Cipondoh Tirtamulya, 5,05 km, aspal basah, tikungan kampung, rumah genteng/warung/mushola/sawah/gapura.
2. Raja #14 Dimas — arena Industri Suryacipta (arenaId 7), rute OSM Kawasan Suryacipta, 4,54 km, senja merah, kerb merah-putih, pabrik/kontainer/truk/lampu merah.
3. Duel + rematch #15/#14 pindah ke arena masing-masing; Raja #13..#1 tetap Cikampek-Purwakarta.
4. Arena raja hanya untuk duel, tidak masuk Pilih Arena, tidak pernah jadi pilihan bebas di save.
5. Banner WEB DEVELOPER di start kedua arena + pemeriksaan log tegak/tidak tercermin.
6. Struktur raja 13..1: satu entri `MRArenaRajaDaftar.cs` + satu entri generator `tools/buat_arena_raja.py` (tema visual baru tetap perlu fungsi prefab/atlas baru).

## Tidak berubah / tidak mundurkan
- Urutan duel 15,14,...,1 tetap (RankBerikutnya 15→1, syarat rank r sesudah r+1 tumbang).
- Rate win persis tabel: #15 91% ... #2 5%, #1 Mr. Idin 1% (`rivals-penuh.json` tidak disentuh).
- JELAJAH tetap langsung Jelajah Karawang.
- Bounty/polisi tetap mati (`MRGerbangC.Aktif = false`), damage + modifikasi body tetap mati.
- Skema save tidak berubah; arenaIndex tidak pernah 6/7.

## File
- Baru: `Scripts/ArenaRaja/` (4 skrip), `Editor/MRArenaRajaImport.cs`, `Resources/ArenaRaja/raja15+raja14/` (atlas/jalan/langit/tanah/layout/route/prefabs), `tools/buat_arena_raja.py`, `tools/pratinjau_arena.py`, `tools/uji-arena-raja/`, `arena-raja/pratinjau/`.
- Diubah 9 file: Game.cs, ArenaDefs, ArenaBukitHalimun, StartBanner, DayLookFix, BootstrapGerbangB, MRSaveV2, MRRajaPenuh, BootstrapGerbangE. Backup di `backup-sebelum-arena-raja-15-14/`.
- Segitiga kasus terburuk (laporan patch): Sedang #15 4.042 seg/50 DC, #14 3.790 seg/33 DC. Belum diukur FPS/RAM HP.

## Verifikasi
- Compile Unity 6000.7.1f1 batchmode: exit 0, 0 error CS (lisensi Personal sempat lepas exit 198, diaktifkan ulang gratis sebelum compile).
- Belum dites HP, belum dibuild. Rate 91%/84% angka sama tapi belum terbukti di lintasan baru (lebih berliku).
