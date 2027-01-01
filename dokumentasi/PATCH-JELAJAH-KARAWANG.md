# PATCH JELAJAH KARAWANG — diterapkan manual (1 Jan 2027)

Basis patch: repo lama `3d784a0` (LAPORAN.md patch). Digabung manual ke project
lokal yang sudah jauh lebih maju — **tidak ada kemajuan lokal yang dimundurkan**
(menu baru, garasi/showroom/kelas/blacklist/mobil raja, arena Cikampek+Halimun
saja, kerusakan mati, modif body mati tetap). Versi tetap **0.9.4 code37**.
**Belum build APK** (sesuai aturan: build hanya kalau Idin suruh).

## Yang diambil dari patch

- Menu **JELAJAH KARAWANG** + atribusi ODbL (menu, HUD, peta penuh).
- Dunia kota OSM 598 km: streaming ubin 1 km (663 ubin, muat <450 m, buang
  >650 m, siluet LOD 1.100 m), floating origin, dinding tepi jalan, flyover.
- Start Galuh Mas (Jalan Raya Galuhmas) + banner WEB DEVELOPER.
- Bengkel drive-in **9 titik**, selalu terbuka (tanpa cek dikejar/cooldown).
- Misi antar **23 beacon** (60 + 50 koin/km), traffic lajur kiri,
  minimap bergeser, peta penuh, nama jalan di HUD.
- File baru: `Scripts/Karawang/` (BootstrapKarawang, MRKarawangDunia,
  MRKarawangGraf), `Resources/Karawang/**` (663 ubin + graf + siluet + titik
  + 13 tekstur), `Resources/MRShaders/MRKota.shader`,
  `Editor/MRKarawangImport.cs` (ASTC 6×6 Android).
- Hook file lama setara `perubahan-file-lama.patch`, manual:
  - `Game.cs`: `SiapkanKarawang()` di Awake, `KwSetelahShow(s)` di Show,
    `AkhiriKarawang()` di StartRace + ExitRace, `UpdateKarawang` di
    UpdateRace (sebelum cabang Jelajah lama), `KwVisualMobil` di
    UpdateCarVisuals.
  - `MRBengkel.BangunDi(...)` baru. `DayLookFix.EnterTerbuka(...)` baru.
- `tools/karawang/` disalin ke `~/workspace/midnight-rush/tools/karawang/`.
- Data `arena-karawang-kota/` patch **tidak menimpa** data lokal riset
  (file beda); versi patch disimpan di
  `arena-karawang-kota/versi-patch-jelajah/`.

## Yang DIBUANG dari patch (tidak dihidupkan)

Sistem bounty/polisi sudah dibuang total lokal (`MRGerbangC.Aktif=false`),
jadi dari BootstrapKarawang dihapus total:

- Tombol TERIMA KONTRAK, kontrak polisi Heat, spawn polisi + lampu/sirine
  (`KwTickKejaran`, `KwTambahPolisi`, `KwJeda`, panel hasil kejaran
  LOLOS/TERTANGKAP, referensi `MRBounty`/`MRHeat*`/`hudKejaran`/
  `MRAudioKejaran`), BUSTED/cooldown/impound/denda.
- Safe house: tombol KE SAFE HOUSE, `KwTickSafeHouse`, `KwKeSafeHouse`,
  titik/dot/legenda safe house, cek `safeHouse.Boleh(...)` di bengkel.
- `MRKarawangUnit` (unit polisi di graf) + `TitikMundur` (spawn polisi).
- `MRPolisi.cs` **tidak disentuh** (polisi mati, semicolon lokal sudah beres).
- Hook `KwJeda` tidak dipasang (isinya hanya sirine/kejaran).

Hasil grep `Scripts/Karawang/`: 0 referensi MRBounty/MRHeat/hudKejaran/
MRAudioKejaran/safeHouse/bavaria_m4_csl.

## Penyesuaian ke lokal

- **Traffic**: indeks patch {30,38,28,31,37,32,33,27} menunjuk model
  museum/lama nonaktif. Diganti 15 model mobile ringan AKTIF lokal:
  MobilBaru 9–13 (kencana_saga, banteng_v8, arjuna_hyper, rimba_rally,
  senja_drift) + MobilSport aktif 16,19,20,21,22,26,34,39,40,41
  (albion_senna, alsace_chiron, toro_sto, veloce_sf90, stuttgart_gt3rs,
  toro_revuelto, stuttgart_amg_one, arjuna_jesko, veloce_huayra,
  albion_valkyrie). Dragon March (42) dikecualikan (eksklusif Raja).
  Jumlah tetap kecil **3/5/7** per kualitas (di-clamp maks 7).
- **Pencahayaan**: patch memakai `EnterTerbuka(1)`; preset 1 lokal adalah
  malam neon arena lama yang sudah dibuang. Diganti `EnterTerbuka(4)`
  (siang cerah Cikampek).
- **StartRace**: `AkhiriKarawang()` menjaga `MRGerbangB.Mode` tujuan, supaya
  preset Mode=Jelajah dari StartJelajah tidak ter-reset ke Balap.
- Tombol PETA naik ke slot bekas tombol kontrak.

## Backup & verifikasi

- Backup file lokal yang diubah:
  `~/workspace/midnight-rush/backup-sebelum-jelajah-karawang/`
  (Game.cs, GerbangB/MRBengkel.cs, Graphics/DayLookFix.cs).
- Compile Unity 6000.7.1f1 batchmode: **exit 0, 0 error CS, 0 shader error**
  (lisensi Personal sempat lepas exit 198, diaktifkan ulang gratis
  `license activate --personal --accept-eula`). Warning CS0618/CS0219 lama
  di Editor/BuildSetup.cs + FlowTest.cs, bukan dari patch ini.
- Belum dites di HP: FPS/RAM/streaming, drive-in bengkel→garasi→keluar,
  misi, peta, floating origin jarak jauh — menunggu build atas perintah Idin.

Data peta © OpenStreetMap contributors, lisensi ODbL 1.0.
