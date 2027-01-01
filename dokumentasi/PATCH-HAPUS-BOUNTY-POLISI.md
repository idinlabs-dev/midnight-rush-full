# Patch: sistem bounty polisi dibuang total

Perintah Idin 1 Jan 2027: sistem bounty polisi buang total. Patch saja,
TIDAK dibuild (build hanya atas perintah Idin). Versi tetap 0.9.4 code37.
Backup semua file tertimpa/terhapus (51 file) di
`backup-sebelum-hapus-bounty-polisi/` (struktur path project dipertahankan).

## Dimatikan di sumbernya

- `MRGerbangC.Aktif = false` (pola sama seperti `MRDamageBodi.Aktif`):
  `SedangDikejar` selalu false, bengkel selalu boleh dimasuki.
- `MRKontrakKejaran.TerimaKontrak` selalu false; `Tick` selalu Aman;
  `TambahUnit`/`HeatMinimal`/`PindahJalan`/`TickRoadblock` early-return;
  sirine dipaksa mati. `MRPolisi.Bangun` return null — polisi tidak bisa
  spawn di mode apa pun. `MRPolisiLogika.Tick` tidak pernah
  Terdeteksi/Dikejar/BUSTED/cooldown. `MRRoadblockLogika.Tick` selalu
  Hilang — roadblock tidak pernah muncul.
- Heat: `MRHeatLanjut` tidak memuat data, `Untuk()` null, eskalasi heat
  selalu 0 dan tidak pernah naik; `MRKarierLanjut.HeatTerbuka()` 0;
  `MRHeatPerMobil` heat selalu 0, `Ditahan()` selalu false, impound/
  strike/tebus/pursuit-breaker no-op, ganti cat tidak menyentuh heat.
- Kontrak sulit endgame dibuang: daftar kontrak dikosongkan di kode +
  JSON, `MulaiKontrakSulit` 0, penyelesaian tidak memberi/mengambil
  koin/bounty. Tab KONTRAK SULIT di ENDGAME dihapus (tab tersisa
  REMATCH RAJA + TANTANGAN KELAS, diperlebar).
- Ekonomi bounty mati: `MRBounty.HitungBountySesi` 0, `Selesaikan`
  tidak mengubah koin/bounty dan tidak ada denda; speedtrap Jelajah
  hadiah koin saja; syarat part mengabaikan bounty; ringkasan cloud
  bounty 0; pembuka karier tidak membaca bounty.

## UI yang dihapus

- Tombol TERIMA KONTRAK di HUD Jelajah; beacon KONTRAK KEJARAN di
  Jelajah (JSON + kode, beacon sprint/time trial tetap); pilar
  "KONTRAK HARIAN" diganti label "MISI HARIAN" (misi drift/kurir/dll
  tetap jalan, hadiah koin).
- HUD kejaran dihapus total: `MRHudKejaran.cs` + `.meta` dihapus
  (ada di backup), tidak ada lagi teks HEAT/BOUNTY SESI/BUSTED/
  cooldown/status dikejar, dot polisi minimap, layar hasil
  LOLOS/TERTANGKAP, pesan HEAT/roadblock/pursuit breaker.
- Blacklist: kolom/bar Bounty dihapus, ringkasan tanpa Heat; kartu
  menampilkan syarat kemenangan saja.
- FITUR LANJUTAN: daftar HEAT TERSIMPAN PER MOBIL dihapus. Popup
  impound/DITAHAN POLISI dihapus; tombol mobil tidak lagi
  "DITAHAN — TEBUS"; tantangan kelas tidak menolak mobil ditahan;
  cat garasi/showroom tidak menampilkan heat turun; petunjuk bengkel
  "lolos dulu dari polisi"/safe house dihapus (bengkel selalu terbuka).

## Syarat raja / progres

- Syarat duel raja hanya urutan rank + kemenangan balap
  (`MRRaja` + `MRRajaPenuh`); `reqBounty` diabaikan di kode dan
  dipaksa 0 saat data dimuat. JSON rivals `reqBounty` memang sudah 0
  semua (15/15) dan `reqWins` 0, jadi tidak ada progres yang terkunci.
- Dragon March/Mr. Idin, garasi, showroom, kelas, menu baru, arena
  Cikampek saja, damage mati, modif body terhapus, model mobile:
  tidak disentuh selain penghapusan heat/ditahan di atas.

## Save lama aman

- Field lama tetap ada di `SaveData` (bounty, heatPerCar, heatCatSiap,
  impoundStrike, mobilDitahan, tahanSisa, kontrakSulitSelesai) supaya
  save lama terbaca; normalisasi menolkan semuanya — mobil lama yang
  sempat ditahan bebas lagi. Import save lama tidak ditolak karena
  bounty; pesan import hanya menampilkan koin.

## Audio

- Hook `MRAudioKejaran` tidak disambungkan; loop sirine tidak dibuat;
  klip police/siren/bounty/heat_up/busted/evaded/dikepung tidak
  di-preload dan tidak dipanggil; API lama
  SirenSet/PoliceDetected/PoliceChaseStart/HeatUp/Busted/Evaded/
  BountyGain jadi no-op; suara finis tidak lagi memakai bounty_gain.
  File audio di Resources tidak dihapus.

## Data JSON dinolkan

bounty.json, heat1/2/3.json (unit 0, roadblock false),
kontrak-kejaran.json, roadblock.json (bountyTembus 0),
polisi-lanjut.json, endgame.json (kontrakSulit []),
aktivitas.json (beacon kontrak dibuang, hadiahBounty 0),
katalog-upgrade.json (syarat bounty 30000 → 0).

## File diubah

49 file diubah + 2 dihapus (MRHudKejaran.cs/.meta). Inti:
GerbangC (MRGerbangC, BootstrapGerbangC, MRBounty, MRKontrakKejaran,
MRPolisi, MRPolisiLogika, MRRaja), GerbangD (MRRajaPenuh,
MRBlacklistPenuh, MRKarierLanjut, MRHeatLanjut, MRRoadblockLogika,
BootstrapGerbangD), Pengembangan9 (MRHeatPerMobil, MREndgame,
BootstrapPengembangan9, BootstrapPengembangan9Menu,
BootstrapPengembangan9Polisi jadi stub, BootstrapPengembangan9Efek,
MRSaveV5, MRTantanganKelas, MRCloudSync), GerbangE (MRAktivitasJelajah,
BootstrapGerbangEAktivitas, BootstrapGerbangE, MRSaveV4,
MRAktivitasLanjut), GerbangB (MRSaveV2, MRJelajah, MRBengkel,
BootstrapGerbangB), Game.cs, MRAudioPack.cs, Kelas/BootstrapShowroom.cs,
Pengembangan10 (BootstrapPengembangan10, MRUkurPerforma,
MRPemantauPerforma, MRPembukaKarier), Pengembangan11/MRProgresPart.cs,
+ 10 JSON di atas. Sisa logika polisi lama tinggal sebagai kode mati di
balik flag Aktif=false (tidak terjangkau), sama seperti pola damage.

## Verifikasi

Unity 6000.7.1f1 batchmode compile saja (lisensi Personal aktif, tidak
perlu aktivasi ulang): exit 0, 0 error CS. Warning tersisa hanya
unreachable-code dari flag mati + obsolete lama. Audit grep: tidak ada
string UI bounty/polisi/heat/BUSTED/roadblock/kontrak kejaran/ditahan,
tidak ada penulisan `.bounty +=/-=`. APK TIDAK dibuild. Belum dites di HP.
