# Patch: hapus semua arena kecuali Cikampek-Purwakarta (1 Jan 2027)

Perintah Idin: hapus Kota Neon, Jalan Tol, Pegunungan, Ngarai Gurun.
Arena nyata OpenStreetMap berikutnya dibangun ulang nanti atas perintah Idin;
patch ini tidak mencari/menambah arena baru. **Tidak dibuild** (versi tetap
0.9.4 code37), sesuai aturan build hanya ketika Idin suruh.

## Yang diarahkan ke Cikampek-Purwakarta (indeks 4 dipertahankan)

1. Menu Pilih Arena: satu kartu besar CIKAMPEK – PURWAKARTA.
2. Satu pintu `ArenaAktif => ArenaCikampek`: Balap Cepat, Jelajah, duel
   Blacklist/Raja, tantangan kelas, Sprint/Time Trial, kontrak kejaran.
3. Distrik tunggal `distrik_cikampek` (nama Cikampek-Purwakarta, arenaIndex 4),
   gerbang transisi kosong; aktivitas Jelajah (beacon/bengkel/speedtrap/
   lanjutan) digabung ke Cikampek, traffic satu entri Cikampek.
4. Data JSON arena -> 4: rivals, rivals-penuh (15 Raja), kontrak-kejaran,
   sprint-timetrial (nama SPRINT CIKAMPEK / TIME TRIAL CIKAMPEK-PURWAKARTA),
   tantangan-kelas. Validator Raja/tantangan mewajibkan arena 4.
5. Cutscene preset: satu entri Cikampek. Narator arena: hanya Cikampek.
6. Bengkel Jelajah: splineS -1 (otomatis ruas paling lurus Cikampek).
7. Save lama aman: normalisasi memaksa arenaIndex=4 dan
   distrikTerakhir=distrik_cikampek; id distrik lama (kota/tol/kampung)
   diarahkan ke Cikampek; ArenaSave.Selected selalu Cikampek.
8. `BangunDunia` hanya membangun Cikampek (MRCikampekWorld + banner Idin).

## Yang dihapus (backup lokal dulu)

Backup: `backup-sebelum-hapus-arena/` (485 file, 37.482.226 byte) berisi aset
dan kode/JSON sebelum patch.

Aset terhapus total 36.519.457 byte (~34,8 MB):
1. `Resources/MRWorld/` seluruhnya (GLB arena0-3, layout, prefabs, Tex).
2. `Resources/MRReal/` seluruhnya (kota.bytes, tol.bytes, Tex).
3. `Resources/UI/arena_kota/tol/gunung/gurun.jpg`.
4. Narator suara kota neon/pegunungan/ngarai gurun.
5. `Resources/Tex/` khusus arena lama: asphalt, sidewalk, barrier, facade,
   billboard, sign, vsign, skyline, checker, chevron, marking, banner.png.
   Dipertahankan: banner_idin, carbon, livery mobil, flame/glow/halo/smoke/
   spark/streak.

Kode terhapus: ArenaBuilder, MRWorld, MRReal, CityLife, ArenaAtmosphere,
MRDuniaKampung, MRWorldImport (editor), TrackBuilder (Spline/MeshBuilder
tetap), def arena lama di ArenaDefs, preset cahaya arena lama di DayLookFix
(preset Cikampek + showroom tetap), ArenaProps dipangkas jadi MeshBuilder
banner saja. SimTest editor memakai spline Cikampek.

Resources sekarang 81.317.596 byte. ArenaCikampek, banner, UI, mobil utuh.

Catatan jujur: nilai enum ArenaId lama (0-3) dipertahankan hanya agar
save/data lama terbaca; tidak ada arena yang bisa dipilih/dibangun selain
Cikampek. Perilaku visual Cikampek tidak diubah (Convert + NeonDecor
DayLookFix tetap jalan seperti build yang sudah lancar di HP).

## Verifikasi

Unity 6000.7.1f1 batchmode compile saja: exit 0, 0 error CS.
Belum dites HP karena belum build.
