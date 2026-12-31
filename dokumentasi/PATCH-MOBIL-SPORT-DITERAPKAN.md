# Patch Mobil Sport Elit — Diterapkan (belum dibuild)

Tanggal: 31 Des 2026. Patch `midnight-rush-mobil-sport-fix.zip`
(14.668.178 byte, 360 file) dari GitHub `mobilbaru/`. Tes logika 349 lulus
menurut Idin. Project tetap **v0.9.1 code 34**, Unity tidak dijalankan,
APK tidak dibuat. Build menunggu perintah gas Idin.

## Cara pasang yang dilakukan
Patch ternyata sudah terintegrasi penuh oleh Idin (basis Pengembangan 11):
42 mobil, Pilih Mobil 5 halaman, ekonomi 42 baris, save lama aman, kredit
CC-BY. Karena project sudah berisi P11 + mobil baru 5 GLB + hook audio +
unlock pengembangan, pemasangan dilakukan selektif, bukan timpa mentah:

- **35 file baru disalin**: 28 GLB `Resources/MobilSport/` + `mobil-sport.json`,
  5 script `Scripts/MobilSport/`, menu Editor `MRMobilSportCek.cs`
  (Midnight Rush > Mobil Sport > Cek 28 GLB).
- **11 file merge 3-arah** (basis patch P11): Game.cs (42 mobil, 5 halaman
  Pilih Mobil, thumbnail per halaman, kredit CC-BY mobil sport),
  Car.cs (fallback MobilSport -> MobilBaru -> Models), CarThumbnails,
  OpponentStyle (pool lawan sport digabung dengan pool mobil baru),
  BootstrapGerbangB, MRSaveV2 (JumlahMobil dinamis = CarNames.Length,
  CatBawaan 42), MRTraffic, BootstrapPengembangan11,
  BootstrapPengembangan9Menu, MRSaveV5, ekonomi-mobil.json (42 baris).
  Konflik diselesaikan ke versi dinamis patch.
- **2 file versi patch utuh**: BootstrapMobilBaru.cs,
  MRMobilBaruRegistrasi.cs (IndeksAwal konstanta, bug lama diperbaiki Idin).
- **4 file project dipertahankan** agar unlock/audio tidak mundur:
  rivals.json + rivals-penuh.json (syarat Raja tetap 0),
  MRKarierLanjut.cs (Heat 3 langsung), MRJelajah.cs (hook nitro audio),
  MRTantanganKelas.cs (clamp dinamis project lebih baik).
- Patch tidak berisi global settings stripping mati; stripping tetap
  `m_StripUnusedVariants: 1`.
- Backup sebelum pasang: `backup-sebelum-mobil-sport/scripts-resources-v0.9.1.tar.gz`.

## Hasil
- **Menu Pilih Mobil total 42 mobil**: 9 lama + 5 mobil baru (9..13) +
  28 mobil sport elit (14..41), 5 halaman, thumbnail per halaman.
- Save lama aman: array per-mobil diperpanjang dinamis, semua mobil
  unlock (loop unlock pengembangan dipertahankan, ekonomi 42/42
  `terbukaAwal: true`), Blacklist tetap terbuka, Heat 3 tetap.
- Lawan AI: pool sport (RX-7, F40, Supra, SVJ, Senna) saat pemain pakai
  mobil sport; pool lama + mobil baru tetap untuk mobil lain.
- Kredit CC-BY mobil sport tampil di jalur kredit Pengaturan yang ada
  (F40/Supra Black Snow, Aventador BlackCube, Senna lukas.ohmer,
  RX-7 Lexyc16, Huracán Galaxy Car Showroom, F1 LM No Limits,
  AMG GT Yan Carvalho, M4 SRT Performance). Salinan `KREDIT-CC-BY.md`
  patch disimpan sebagai `KREDIT-CC-BY-MOBIL-SPORT.md`.
- **Menu Showroom baru: TIDAK ada di patch.** Showroom yang ada tetap
  panggung garasi/modif lama; menu SHOWROOM tersendiri belum dikerjakan.
- Audio utuh 36 file, hook Game.cs 21 titik + RivalSting + NitroIgnite
  tetap tersambung. ArenaCikampek + MRReal utuh.
- Verifikasi: 28 GLB MobilSport + 5 GLB MobilBaru terpasang, semua JSON
  Resources valid, tidak ada nama file/kelas .cs ganda, tidak ada sisa
  penanda konflik, tidak ada clamp/array sisa 14 mobil, kurung Game.cs
  seimbang.

## Catatan Idin (belum berubah)
- 19 mobil buatan skrip placeholder, detail sederhana; Idin mungkin bikin
  GLB-nya langsung nanti karena semua mobil sekarang dinilai jelek.
- BMW M4 res1n (rip CSR2) tidak dipakai, diganti SRT Performance.
- Asal Huracán/M4/F1 LM verifikasi sebelum rilis publik.
- Belum dites Unity/HP; vonis bentuk per gelombang di HP menunggu build.

Status: **siap build**, menunggu perintah gas Idin.
