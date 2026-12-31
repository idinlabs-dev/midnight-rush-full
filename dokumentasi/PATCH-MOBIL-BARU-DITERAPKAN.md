# Patch Mobil Baru diterapkan (31 Des 2026, belum dibuild)

Patch `source-mobil-baru-FIX_1_rsp3.zip` (1.726.488 byte, 28 file) dipasang ke
project v0.9.0 code 33 + P11. **Tidak dibuild, versi tidak naik** — build
sekalian nanti perintah Idin.

## Terpasang
- `Assets/Resources/MobilBaru/`: 5 GLB (kencana_saga 772.304, banteng_v8
  762.524, arjuna_hyper 804.032, rimba_rally 861.944, senja_drift 838.372
  byte) + mobil-baru.json.
- `Assets/Scripts/MobilBaru/` 6 .cs + `Assets/Editor/MRMobilBaruPasang.cs`.
- ArenaCikampek/MRReal/audio 36 file utuh. Tidak ada global settings patch;
  stripping tetap `m_StripUnusedVariants: 1`.
- Backup: `backup-sebelum-mobil-baru/scripts-v0.9.0-p11.tar.gz` +
  `project/Backup_MobilBaru/*.bak` per file yang diedit.

## Sambungan (titik 1+2, persis script Pasang Sambungan, manual headless)
- Car.cs: fallback `Resources/MobilBaru/` sebelum `Models/`.
- Game.cs Awake: `SiapkanMobilBaru();` sesudah `SiapkanPengembangan11();`.
- `MRMobilBaruSambungan.CarRigTersambung = true` → loader memakai GLB final,
  placeholder hanya bila GLB hilang.

## Titik 3: Pilih Mobil + save (dikerjakan Muse, file-nya ada di project)
- Array Bootstrap diperluas 9→14: CarNames/CarSubs/CarStats (dari
  mobil-baru.json)/CarScale 1,1,1/CarModelKeys = id GLB/CarPaintDef =
  warnaBawaan. Indeks global 9..13.
- Kartu Pilih Mobil 14 (lebar kartu disesuaikan, font nama 17), thumbnail
  CarThumbnails 14, gembok 14, RefreshKunci/RefreshThumbnails 14.
- Save: `MRSaveStore.JumlahMobil` 9→14, CatBawaan 14. Normalisasi Pas()
  memperpanjang semua array per-mobil (unlocked/paint/livery/visual/damage/
  heat/impound/stiker/modif/ecu/tuning/preset) — save lama aman, 5 mobil
  baru `unlockedCars=true` (unlock pengembangan), paint = warnaBawaan.
- ekonomi-mobil.json +5 entri urutan 9..13, harga dari mobil-baru.json,
  terbukaAwal true (satu sumber harga tampil; katalog ekonomi wajib 14).
- Semua clamp carIndex 0..8 → 0..CarNames.Length-1 (Game, GerbangB/E,
  Pengembangan9), siklus GantiMobilP11 14, daftar heat P9 14.
- Lawan AI: pool OpponentStyle ditambah 9..13 berselang-seling — mobil baru
  tampil sebagai lawan juga.
- `MRMobilBaruRegistrasi.IndeksAwal` dikunci 9 (array Bootstrap kini 14).

## Verifikasi
- JSON ekonomi 14 + mobil-baru 5 valid. Kurung file edit seimbang.
- Hook audio utuh: Game.cs 21, BootstrapGerbangB 1, MRJelajah 1 titik
  MRAudioPack. Unlock lain tidak berubah.
- Tidak ada kelas ganda baru (Bootstrap partial memang; MRWorld/MeshBuilder
  duplikat lama, bukan dari patch ini).
- 5 GLB diekstrak ke `mobilbaru-assets/mobil-baru/` untuk upload GitHub.
- Belum dikompilasi Unity / vonis HP (sesuai catatan patch user).

Status: siap build sekalian P11 + mobil baru, menunggu gas Idin.
