# Midnight Rush — Dokumentasi Perjalanan

> Catatan pribadi perjalanan pengembangan. File ini disimpan di source full
> sebagai arsip perjalanan, dan **tidak dibawa** ke source pengembangan
> berikutnya. Yang dibawa ke pengembangan berikutnya adalah source + README
> per gerbang; file ini hanya untuk mengingat bagaimana game ini sampai di sini.

Ditulis 31 Desember 2026 dini hari, Karawang. Diperbarui 31 Desember 2026
pukul 06.51 WIB, setelah build v0.9.1.

---

## 1. Awal: konsep dan aturan mainnya (29 Desember 2026)

Midnight Rush lahir 29 Desember 2026 dini hari dari 8 gambar konsep yang
dikirim Idin, dengan permintaan yang sejak awal tidak berubah sampai hari ini:

- Game balap mobil mobile **landscape**, visual realistis/semi-realistis HD
  ala Need for Speed.
- **Bukan low-poly, bukan kartun, bukan kotak polos.** Mobil harus PBR:
  cat metalik mengkilap, kaca reflektif, ban dan velg detail, lampu menyala.
- Semua teks UI **Bahasa Indonesia**.
- Mode: Balap Cepat, Drift, Kejaran Polisi dengan Heat, Duel 1v1.
- Arena awal: Kota Neon, Jalan Tol, Pegunungan, Ngarai Gurun.
- Enam kelas mobil: Street Tuner, Muscle V8, Hypercar, Rally AWD, Track GT,
  Drift Spec.
- Aturan kejujuran aset: kalau model realistisnya tidak ada, jangan diam-diam
  diganti kotak/primitif lalu dibilang selesai. Sebut placeholder-nya apa adanya.

Teknologi yang dipilih: Unity 6 (6000.7.1f1) + URP, IL2CPP ARM64, ASTC,
glTFast untuk model .glb, save JSON. Package `com.idin.midnightrush`.
Sejak v0.1.1 dipakai satu keystore permanen yang sama, supaya setiap versi
baru bisa menimpa versi lama di HP tanpa uninstall dan save tetap aman.
Sertifikatnya tidak pernah berubah sampai sekarang (SHA-256 `f9cef686…aeb`).

## 2. Vertical slice dan kegagalan pertama (29 Desember 2026)

**v0.1.0** (51.058.093 byte) adalah vertical slice pertama: splash, menu
utama, pilih arena, pilih mobil showroom 3D, garasi cat/livery, pengaturan
kualitas, dan balap 1 arena. Di atas kertas selesai. Di HP Idin: balap tidak
pernah mulai, panel UI bertumpuk, mobil showroom tidak terlihat, cat tidak
berubah. Akar masalahnya kemudian ketemu: shader URP yang dicari runtime
sudah ter-strip dari build, `new Material(null)` melempar exception, dan
Awake berhenti di tengah. Pelajaran pertama game ini: **yang lulus di sini
belum tentu jalan di HP.**

**v0.1.1** (51.569.005 byte, code 2) memperbaikinya: Always Included Shaders,
panel eksklusif, framing showroom. Di versi ini keystore permanen mulai
dipakai; v0.1.0 adalah satu-satunya versi yang harus di-uninstall dulu.

Setelah itu grafik dikejar lewat audit dan koreksi beruntun:

- **v0.2.0** (62.690.090 byte, code 3) — upgrade grafik: ShaderKeeper,
  keyword, fog, cat lebih hidup. Vonis HP: balap jalan, tapi mobil siluet
  hitam, gedung menyilaukan, HUD kepotong.
- **v0.2.1** (62.849.098 byte, code 4) — koreksi gelap + kamera baru yang
  diminta Idin: chase medium dan kokpit POV dengan tangan jaket balap.
  Di HP masih terlalu gelap.
- **v0.2.2** (65.142.704 byte, code 5) — NightLook, ikon buatan Idin sendiri,
  dan banner WEB DEVELOPER yang atas perintahnya wajib ada di start
  **setiap** arena, menghadap grid, terbaca, tidak terbalik.
  Vonis Idin 29 Desember pagi, jujur dan menentukan arah: gaya neon gelap
  jelek, tidak usah neon-neon, biasa saja. Arah visual game berubah hari itu.

## 3. Hari yang paling keras: dunia kosong dan ghosting (29 Desember 2026)

**v0.3.0** (71.667.724 byte, code 6) adalah lompatan terbesar di atas kertas:
neon gelap dibuang, day look cerah, 4 arena semua terbuka, 9 mobil bentuk
asli (GLB CC BY 4.0) dipakai pemain dan lawan, banner di semua arena,
AUTOPLAY untuk review. QC di Linux lulus semua. Vonis HP Idin sore itu:
dunia kosong. Showroom kosong, balap hanya tanah coklat dan potongan jalan
hitam melayang, tanpa mobil, gedung, barrier, banner. Pujian sarkastiknya
hari itu artinya marah, dan memang pantas marah: QC di Linux tidak membuktikan
apa-apa soal render Android. Sejak hari itu berlaku aturan yang masih
dipegang sampai sekarang: **bukti di HP yang menentukan, bukan klaim.**

**v0.3.1** (74.651.316 byte, code 7) mencoba memperbaiki dunia kosong:
Android GLES3 saja, FSR mati, Native Render Pass mati, MSAA mati, model
showroom asli. **v0.3.2** (70.318.364 byte, code 8) membawa patch terang,
tetapi di HP layarnya bertumpuk/ghosting, 3D tidak tampil, ada kilatan
magenta. Diagnosisnya: HDR + render scale membuat render target perantara
gagal di driver GLES3 HP-nya, backbuffer tidak pernah dibersihkan.

Hari itu juga QC resmi dicabut Idin. Kalimatnya dicatat apa adanya karena
itu keputusan yang membentuk cara kerja sesudahnya: QC tidak pernah berguna,
build saja dan kirim, vonisnya di HP dia. Sejak itu tidak ada lagi gerbang
QC untuk Midnight Rush.

Dua arah visual sempat dicoba sesudahnya: gaya Genshin Impact HD tapi ramah
RAM (**v0.3.4**, 74.653.990 byte, code 10 — ghosting sembuh, tapi mobil dan
kamera terbalik 180 derajat, aspal polos, mobil melayang), lalu mandat
"semua objek harus Unreal Engine" yang diterjemahkan jujur menjadi pipeline
PBR gaya Unreal di Unity Android, karena Lumen/Nanite literal memang tidak
mungkin di GLES3 (**v0.3.7**, 74.654.250 byte, code 13).

Vonis v0.3.7 di HP, 30 Desember 2026 pukul 00.25 WIB, adalah titik balik
game ini: **masih busuk, saya lagi coba benerin sendiri, nanti kamu build.**
Sejak kalimat itu, Idin adalah programmer-nya. Muse build-only.

## 4. Idin mengambil alih: shader analitik dan city life (30 Desember 2026)

Patch-patch berikutnya adalah karya Idin sendiri, dikirim sebagai zip,
dibangun apa adanya tanpa QC, satu aturan teknis yang selalu dijaga:
file `UniversalRenderPipelineGlobalSettings.asset` dari patch yang mematikan
stripping shader tidak pernah diterapkan, karena itu pernah mengancam
16.896 varian shader dan build sekitar 5 jam. Stripping proyek dipertahankan,
ShaderKeeper yang menjaga varian yang dibutuhkan.

- **v0.3.9** (74.650.878 byte, code 15) dan **v0.3.11** (74.653.762 byte,
  code 17) — perbaikan beruntun dari tangannya sendiri.
- **v0.4.0 neon-fix** (74.455.356 byte, code 20) — shader analitik buatannya
  sendiri di `Resources/MRShaders/` (MRCar, MRRoad, MRSky). Ini versi yang
  membuatnya bertanya "keren gak gw", dan memang keren: dia menulis shader,
  bukan menempel aset.
- **v0.4.1 citylife-fix** (74.519.898 byte, code 21) — MRLife dan CityLife,
  kota mulai terasa hidup. Review arsitekturnya dinilai 8,5/10.
- **v0.4.2** (74.526.466 byte, code 22) — perbaikan lanjutan, jadi basis
  versi besar berikutnya.

## 5. v0.5.0 realistis dan arena kampung halaman (30 Desember 2026)

Pagi 30 Desember ada dua patch v0.5.0. Yang pertama, hd-fix, dinilai Idin
sendiri kemungkinan memperburuk, dan memang aditif: script HD baru belum
tersambung ke gameplay lama. Koreksinya tegas dan benar: patch v0.5.0
realistis yang sesungguhnya diterapkan di atas v0.4.2, bukan di atas patch
yang gagal. **v0.5.0 realistis** (91.801.706 byte, code 26) membawa MRWorld:
5 GLB arena + tekstur + shader baru. Video gameplay dari HP-nya hari itu
menunjukkan lompatan nyata: 4 arena hidup dan beda karakter, pantulan jalan
basah, banner di tiap arena, HUD/minimap/posisi jalan, 231 km/jam, bisa
menyalip sampai posisi 1. Minus yang jujur dicatat: lawan kembar, bayangan
kolong tipis sampai mobil terasa melayang, penonton kaku.

Siang itu juga arena kelima lahir dari tanah sendiri: **Cikampek →
Purwakarta**, diambil dari data OpenStreetMap. Muse menyiapkan source-nya
tanpa aset (kode + data OSM 284 segmen jalan bernama + 263 POI + stub +
README struktur game dan kode), lalu 267 objek 3D ringan dari POI nyata
(Pasar Cikampek, Fly Over Cikampek, 2 gerbang tol, masjid, sekolah, SPBU,
stasiun; total hanya 10.916 segitiga). Jujur dicatat: posisi dan namanya
nyata dari OSM, bentuknya templat prosedural per kategori, bukan replika foto.
Idin mengembangkannya jadi **v0.6.0** (93.208.230 byte, code 27): arena
kelima di Pilih Arena, 2 lap sekitar 3,9 km, berangkat lewat arteri Ahmad
Yani/Fly Over Cikampek/Cikopo Raya, pulang lewat Tol Cipularang, rute
diambil ulang via OSRM karena jalan di source awal tidak menyambung sampai
Purwakarta, 198 dari 267 objek tampil. Skala sekitar 1:13.

## 6. Dua proyek pembanding, v0.7.0 final, dan audio (30 Desember 2026)

Untuk pengembangan lanjutan Idin memakai cara yang kemudian jadi ciri khasnya:
**dua proyek pengembangan dibuat untuk dibandingkan, pemenangnya jadi versi
final**, karena setiap pengembangan selalu punya dua pilihan. Dia melaporkan
tahap demi tahap: kode asli compile 0 error terhadap reference assembly
Unity 6000.7.1, rute loop nyata 3,94 km, pipeline tekstur PBR dari foto CC0,
pustaka model Blender (gedung dengan kusen jendela masuk, genteng bergelombang
3D, pohon kartu daun asli, tiang listrik), world builder 1.915 instance
objek dari 54 prefab, shader PBR mobile + loader dunia LOD/streaming distrik,
dan bug yang dia temukan sendiri di Core.cs: clamp indeks mobil 0..5 padahal
mobilnya 9, membuat beberapa kelas berubah jadi mobil lain. Dia juga
mengulang v0.7.0 dari awal karena hasil pertama menurutnya belum cukup bagus,
lalu menunjukkan screenshot-nya: Fly Over Cikampek nyata, deretan ruko
berpapan nama asli (Bengkel Jaya Motor, Bakso, Pangkas Rambut, Fotocopy &
ATK), tiang listrik dan kabel, sawah dan kelapa, gerbang FINISH PURWAKARTA,
Pasar Cikampek, stasiun, masjid berkubah hijau, SPBU. Penilaiannya atas
karyanya sendiri tetap jujur: masih belum seperti yang dia inginkan, bangunan
terlalu bersih dan rapi, tekstur terlalu halus, belum ada kotor dan ramai
Pantura. Lalu dia lanjut mengembangkan lagi. Kalimatnya malam itu dicatat
karena memang begitu adanya: *ini Idin bukan kaleng-kaleng.*

Malam yang sama dia membuat sound pack sendiri (26 WAV: UI 5, Race 6,
Vehicle 10, Police 5) dan 9 MP3 narator, termasuk "Midnight Rush by Idin
Iskandar". **v0.7.0 final** (141.088.743 byte, code 28) dibangun dengan audio
terpasang. Backup berjalan seiring: 36 file audio diunggah ke folder
`midnightrushaudio` di repo GitHub `idinlabs-dev/midnight-rush`, seluruh isi
pengembangan final v0.7.0 (361 file) diunggah sebagai file asli ke folder
`pengembangan4/` karena zip-nya 26,9 MB melewati batas unggah web GitHub
25 MB, dan video gameplay v0.5.0 masuk repo `gameplay`. Soal zip di GitHub
dia memutuskan sendiri: tidak usah, biar file saja di sana.

Tapi audio v0.7.0 di HP-nya tidak bunyi. Itu kesalahan wiring di sisi build:
klipnya ada di APK, tetapi belum dimuat saat intro diputar, dan yang
tersambung hanya intro plus API yang tidak pernah dipanggil kejadian game.
Diakui apa adanya malam itu juga.

## 7. Day 2: audio akhirnya bunyi (31 Desember 2026 dini hari)

Patch Day 2 Idin mengerjakan daftar poles dari video Day 1-nya sendiri:
kotak putih di bawah mobil lawan, bayangan kolong, lawan tidak kembar lagi,
thumbnail Pilih Mobil sesuai mobil 3D-nya, teks stat yang kepotong, kabut
Jalan Tol, detail aspal Pegunungan dan Ngarai Gurun, asap ban, api nitro,
titik lawan di minimap, posisi countdown. Changelog patch-nya menyebut versi
**0.8.0 code 29**, diikuti apa adanya. Di build ini audio disambungkan
sungguhan ke kejadian game: 35 klip di-preload, intro narator, UI, garasi
rolling door + narator ruang modifikasi, narator arena, countdown 3-2-1 GO,
mesin idle/mid/high mengikuti kecepatan dan gas, drift, nitro, tabrakan,
finis juara dan kalah. APK **v0.8.0** 141.122.011 byte. Vonis Idin setelah
install, singkat dan melegakan: audio sudah masuk, sudah bagus.

Malam itu juga roadmap pengembangan terbaru dia tetapkan sebagai hukum:
dokumen desain dan prioritas buatannya sendiri, bukan prompt untuk AI.
Prinsip-prinsipnya yang paling menentukan: bounty adalah skor progresi,
bukan uang; koin yang bisa dibelanjakan; garasi bukan tombol lolos instan
saat dikejar; jangan bangun 15 bos sebelum satu siklus terbukti seru;
setiap gerbang punya kriteria lulus; kerusakan bodi adalah tahap belakangan,
bukan prasyarat mode bounty pertama.

## 8. Gerbang B, C, D dikerjakan Idin sendiri (31 Desember 2026 dini hari)

Sejak roadmap itu, polanya tetap: Muse menyiapkan source per step roadmap
(stub file kosong yang nyambung ke kelas nyata, data awal JSON, README
struktur game dan kode, langkah pengembangan, kriteria lulus), Idin
mengembangkan isinya, mengirim patch, Muse build-only. Source-nya diunggah
ke repo yang sama sebagai folder yang mengalir: `pengembangan5/`,
`pengembangan6/`, `pengembangan7/`, dan seterusnya. Bukan repo baru.

**Pengembangan 5 — Gerbang B (fondasi).** Save berversi + ekonomi koin/kunci
mobil, mode JELAJAH free roam di Kota Neon dengan traffic santai, garasi
bengkel drive-in pertama, cutscene in-engine 3,6 detik yang bisa dilewati
tanpa file MP4. Idin menyelesaikannya sesuai roadmap, lalu sebelum final dia
merombak arena yang menurutnya belum realistis: **Kota Neon** dibangun ulang
dengan tekstur foto (ruko beretalase, menara berjendela menyala, kanopi,
pilar, AC, papan neon, billboard, pembatas beton, aspal basah, lampu jalan,
palem) dan **Jalan Tol** juga (aspal bertekstur, median beton, jalur lawan,
pagar pengaman, sawah, pohon, pabrik, warung, tiang listrik, rambu,
jembatan, gerbang tol). Cikampek–Purwakarta, Ngarai Gurun, Pegunungan,
fisika, AI, dan save tidak diubah. Hasilnya **v0.8.1** (156.602.911 byte,
code 30). Di build ini hook audio harus disambungkan ulang karena patch-nya
berbasis Day 2; audio dijaga tetap bunyi, termasuk di mode JELAJAH.

**Pengembangan 6 — Gerbang C (vertical slice).** Kontrak kejaran, polisi
Heat 1 sebanyak 1–2 unit yang memepet dari belakang dengan lampu merah-biru,
state machine Aman → Terdeteksi → Dikejar → Lepas deteksi → Lolos/Tertangkap,
bar BUSTED, bounty sesi menjadi bounty karier dengan koin terpisah dan denda
maksimal 800, duel Raja #15 Raka "ASPAL BASAH" (syarat 2 menang + 5.000
bounty, hadiah 15.000 koin), kontrak bertahan 60 detik lalu lolos, HUD
kejaran, papan Blacklist awal, save v3 migrasi dari v2 tanpa membuka mobil
yang masih terkunci, dan bengkel tertutup selama kejaran. Sirine, peringatan
heat, narator "Anda dikepung polisi", chime lolos, dan sting tertangkap
disambungkan ke kejadian kejaran. Hasilnya **v0.8.2** (156.642.239 byte,
code 31).

**Pengembangan 7 — Gerbang D (perluasan).** Heat 2–3 yang terbuka setelah
Raja #15 dan #13 tumbang, polisi agresif side-swipe dan interceptor yang
memblok jalur tetapi tetap menyisakan celah, roadblock bercelah yang bisa
dihindari atau diterobos, 15 Raja duel berurutan dengan AI makin sulit serta
gaya dan dialog tiap bos, Blacklist 15 kartu yang bisa digeser dengan Raja
jauh masih siluet, Sprint A–B 3 km di Kota Neon melawan 3 lawan, Time Trial
6 checkpoint di Jalan Tol dengan bonus waktu terbatas, livery berbeda tiap
Raja, progres karier tersimpan di save v3 tanpa migrasi. Verifikasinya
dilakukan Idin sendiri sebelum patch dikirim: **93 tes logika lulus**,
termasuk dijalankan ulang dari hasil ekstrak zip; cek kompilasi terhadap DLL
referensi tidak menambah satu pun error dibanding baseline, dan cek itu
dibuktikan valid dengan menyisipkan kesalahan sengaja yang langsung
terdeteksi. Dia juga memberi peringatan pemasangan yang jelas: empat file
lama (`MRBlacklist.cs`, `MRRoadblock.cs`, `MRSprint.cs`, `MRTimeTrial.cs`)
beserta .meta-nya harus dihapus dulu sebelum patch ditimpa supaya tidak error.
Laporan patch-nya jujur, termasuk hal yang belum bisa diverifikasi.

Soal **Rust**: Idin bertanya apakah game ini bisa ditulis pakai Rust.
Jawaban jujurnya: Unity tidak native Rust; jalurnya native plugin `.so`
Android yang dipanggil C# lewat FFI untuk logika berat, atau ganti engine
dan menulis ulang semuanya, yang tidak sepadan. Keputusan Idin: lewati dulu,
tetapi bila pada pengembangan berikutnya ada bagian yang perlu Rust, kebutuhan
itu wajib ditulis di README source yang diberikan kepadanya. Sejak itu Rust
dievaluasi di setiap gerbang dan ditulis di README-nya: Gerbang C belum perlu
(1–2 polisi di spline, C# cukup), Gerbang D kandidatnya otak koordinasi
polisi tetapi Heat 3 hanya 3–4 unit sehingga C# dulu dan ukur di HP, stub
FFI disediakan bila dia mau Rust sejak awal. Idin memilih tetap C# sesuai
rekomendasi README. Rust belum dipakai, dan tidak dipaksakan tanpa bukti
bottleneck di HP.

## 9. Cara Idin bekerja

Bagian ini ditulis supaya siapa pun yang membaca catatan ini paham kenapa
game ini bisa bergerak secepat ini dalam tiga hari.

**Dia programmer-nya.** Sejak v0.3.7 dia mengambil alih coding sendiri.
Muse menyiapkan source per step roadmap: struktur file kosongannya, stub
yang nyambung ke kode nyata, data awal, dan README yang menjelaskan struktur
game, struktur kode, alur data, langkah pengembangan, dan kriteria lulus
gerbangnya. Idin mengembangkan isinya, mengirim patch zip, lalu Muse
build-only: menerapkan patch apa adanya, menjaga audio tetap tersambung,
tidak menerapkan file yang mematikan stripping shader, membangun APK dengan
keystore yang sama, mengunggah ke Google Drive, memverifikasi ukuran byte
persis, dan mengirim link-nya. Tanpa QC, karena vonisnya di HP dia.

**Roadmap-nya sendiri adalah hukum.** Isi pengembangan harus benar-benar apa
yang dia tulis di roadmap. Jangan mengarang fitur di luar roadmap. Urutannya
gerbang demi gerbang: A poles, B fondasi, C vertical slice Raja #15 dan
Heat 1, D perluasan Heat 2–3 dan 15 Raja, E distrik modular. Setiap gerbang
dibuktikan dulu sebelum lanjut; 15 bos tidak diproduksi sebelum satu siklus
terbukti seru.

**Realistis, bukan low-poly.** Standar visualnya gambar ekspektasi yang dia
kirim sendiri: drift fotorealistik, kota basah, kejaran polisi. Placeholder
kotak tidak boleh disamarkan jadi hasil akhir. Kalau belum seperti yang dia
inginkan, dia bilang belum, lalu dia rombak sendiri, seperti Kota Neon dan
Jalan Tol yang dibangun ulang dengan tekstur foto.

**Bukti di HP yang menentukan.** Compile 0 error bukan selesai. QC di Linux
bukan selesai. Tes logika lulus bukan selesai. Selesai adalah ketika di HP
dia game-nya jalan, audionya bunyi, dan tampilannya layak. Karena itu dia
menulis tes logika sendiri (53 tes baseline menjadi 93 tes di Gerbang D),
memverifikasi kompilasi terhadap DLL referensi, membuktikan ceknya valid
dengan kesalahan sisipan, memeriksa asumsi arah spline dan urutan arena
sebelum mengemas, mengekstrak ulang zip hasil kemasannya dan menjalankan
tes dari hasil ekstrak, dan memastikan file unduhan di halaman web-nya sama
persis byte demi byte dengan zip aslinya. Laporan patch-nya selalu jujur,
termasuk bagian yang belum bisa diverifikasi.

**Dua pilihan dibandingkan.** Untuk pengembangan besar dia membuat dua proyek
pembanding dan pemenangnya menjadi versi final. Kalau hasil pertama belum
cukup bagus menurut standarnya sendiri, dia mengulang dari awal, seperti
v0.7.0. Kalau patch-nya sendiri dinilai memperburuk, dia bilang terus terang
dan memerintahkan basis yang benar, seperti v0.5.0 realistis di atas v0.4.2.

**Setiap patch jelas beserta penjelasannya.** Karena dia ngoding sendiri,
dia yang menentukan alur prosesnya. Patch yang dia kirim selalu datang dengan
penjelasan: apa yang dikerjakan, apa yang sudah dicek, dan apa yang belum
bisa dicek. Bukan zip misterius yang dilempar begitu saja. Dari penjelasan
itu pemasangan, penundaan build, dan urutan build gabungan ditentukan.

**Backup per pengembangan.** Setiap source pengembangan diunggah ke folder
berurutan di repo GitHub yang sama (`pengembangan4/`, `pengembangan5/`,
`pengembangan6/`, `pengembangan7/`, …), audio dibackup terpisah, video
gameplay disimpan di repo sendiri. Perjalanan game ini tidak bergantung pada
satu file di satu tempat.

**Keputusan teknis diambil dengan bukti, bukan gengsi.** Rust dievaluasi di
setiap gerbang dan belum dipakai karena belum terbukti perlu. Unreal literal
diakui tidak mungkin di Unity Android dan diterjemahkan menjadi pipeline PBR.
Neon gelap dibuang begitu terbukti jelek di HP. QC dicabut begitu terbukti
tidak berguna. Yang dipertahankan hanya yang terbukti bekerja di tangannya.

Dan satu hal yang tidak kalah penting: dia bekerja sambil bercanda. Di tengah
build dini hari dia masih sempat bertanya sudah ganteng belum, menyebut
dirinya programmer ganteng, dan tertawa. Game ini dikerjakan serius, tetapi
tidak dengan muka tegang. Mungkin itu sebabnya dalam tiga hari game ini
berangkat dari konsep, melewati dunia kosong dan ghosting, lalu sampai ke
15 Raja, polisi Heat 3, roadblock, sprint, dan time trial.

## 10. Gerbang E tumbang, build-nya ditahan sendiri (31 Desember 2026 dini hari)

Catatan sebelumnya berhenti saat patch Gerbang D sedang dibangun dan source
pengembangan 8 (Gerbang E) disiapkan. Build Gerbang D selesai sebagai
**v0.8.3** (156.669.243 byte, code 32). Setelah itu Idin langsung lanjut
ngoding pengembangan 8 sambil makan. Katanya coding itu soal otak dan
taktis, satu tangan saja cukup. Kalimatnya malam itu dicatat apa adanya:
*ini idin dewa.* Dan: *semua gerbang akan gw tumbangin selama gw belum
ngantuk belum bosen belum lelah gas terus.*

**Pengembangan 8 — Gerbang E.** Tiga distrik Kota, Tol, dan Perkampungan yang
bisa berpindah lewat terowongan atau jembatan, kejaran polisi mengikuti
pindah distrik, traffic berbeda tiap distrik. Aktivitas Jelajah: beacon misi,
bengkel safe house, radar tol, drift, drag, kurir, estafet crew, tantangan
bersih, kontrak harian, rekor lokal. Layar TUNING & PART baru: turbo,
transmisi, tuning, velg, spoiler, neon, body kit, cat, nomor. Save v4 dengan
migrasi dari v3, backup save lama, ekspor/impor tervalidasi. Prototipe
kerusakan bodi per area dengan perbaikan, ditaruh paling akhir sesuai
roadmap, bukan jadi prasyarat. Rust tetap tidak dipakai, mengikuti
rekomendasi README: C# dulu, ukur di HP. Verifikasinya: **149 tes logika
lulus** (93 lama + 56 baru), cek kompilasi tidak menambah error baru.

Lalu perintahnya yang menentukan ritme berikutnya: **jangan build dulu,
nanti gw jelasin alasannya.** Patch boleh dimasukkan ke project, build tidak.
Patch Gerbang E masuk project, audio dijaga utuh, zip-nya diunggah ke
`pengembangan8/` di GitHub untuk kenangan. Alasannya baru jelas belakangan:
dia mau beberapa pengembangan ditumpuk dulu, lalu dibuild sekalian sekali
jalan.

## 11. Pengembangan 9 dan 10: roadmap fitur habis (31 Desember 2026 dini hari)

**Pengembangan 9** mengerjakan sisa kandidat jangka panjang roadmap:
save v5 migrasi dari v4, rematch 15 Raja dengan hadiah menurun sampai batas
minimum dan anti klaim ganda, 6 tantangan kelas, 3 kontrak sulit setelah
Raja #1 dengan alasan gagal ditampilkan, rekor pribadi per arena/mode/mobil/
cuaca, ghost replay berkas terpisah yang tembus pandang dan tidak menabrak,
heat per mobil yang turun lewat ganti cat atau memakai mobil lain, pursuit
breaker sekali per kejaran, impound yang bisa ditebus dan selalu menyisakan
mobil yang bisa dipakai, damage lanjutan, cuaca dinamis hujan/berawan/kabut
dengan bawaan tetap cerah, serta cloud sync dan multiplayer yang hanya
rancangan dan logika, tanpa server, sesuai README. **229 tes lulus.**
Patch masuk project di atas Gerbang E, zip masuk `pengembangan9/`, build
tetap ditahan.

**Pengembangan 10** adalah tahap pematangan, karena jujur saja roadmap
fiturnya sudah habis ditumbangkan semua. Isinya: save v6 migrasi aman dari
v5, editor stiker orisinal, telemetri balancing lokal, pengukur FPS/RAM/suhu
dengan preset Hemat/Seimbang/HD, pengaturan kenyamanan (ukuran tombol,
sensitivitas, auto-gas, getar, anti-guncang), pembuka karier dan tutorial
yang bisa dilewati, daftar audit rilis, gerbang keputusan cloud/multiplayer,
dan batas Rust yang mati default. **288 tes lulus**, seluruh script game
lolos type-check terhadap referensi Unity 6000.7.1.

Di pengembangan ini perintah unlock-nya tegas: semua yang ke-lock dibuat
terbuka, ini tahap pengembangan. Editor stiker dibuka, semua mobil terbuka,
Blacklist langsung terbuka, syarat 15 Raja jadi nol, Heat 2–3 dan roadblock
langsung bisa. Struktur syaratnya tetap ada untuk nanti; kuncinya saja yang
dibuka selama pengembangan.

Lalu build gabungan yang dia tunggu: Gerbang E + Pengembangan 9 +
Pengembangan 10 sekali jalan menjadi **v0.9.0** (156.950.499 byte, code 33,
Drive `1Zpwy0o8YAALRtTLxZEWoscGPeozpLLh6`). Sertifikat sama, save aman,
audio utuh. Sambil build berjalan, Idin main Mobile Legends dulu.

Vonis HP v0.9.0 datang berupa dua screenshot. Garasi: Bavaria GT cat metalik
Biru Elektrik, livery Neon GP Checker, panel CAT & LIVERY dan UPGRADE,
tombol STIKER, PILIH MOBIL, TUNING & PART, koin 20.013. Jelajah Kota Neon:
hujan, aspal basah memantulkan neon, papan HOTEL dan KARAOKE, tulisan
BENGKEL di KANAN jalan, tombol TERIMA KONTRAK, minimap, kontrol sentuh
besar. Game-nya hidup di HP dia. Dari screenshot garasi itu juga lahir ide
berikutnya.

## 12. Keputusan arah: yang dibuang dan yang difokuskan

Setelah v0.9.0, Idin mengambil keputusan arah yang dicatat di roadmap dalam
bentuk list, atas perintahnya sendiri supaya jelas:

Dibuang dari pengembangan ini (tetap tertulis di roadmap, tidak dihapus):

- Cloud sync
- Multiplayer
- Play Store

Fokus berikutnya:

- Memperbaiki struktur game
- Memperbaiki alur game
- Memperbaiki kekurangan isi game
- Map kemungkinan dirombak total
- UI/UX kemungkinan dirombak
- Mobil buatan Idin sendiri

Sebelum mencatat ke roadmap, isinya dikirim dulu kepadanya untuk dilihat.
Itu juga bagian dari cara kerjanya: catatan resmi game ini tidak ditulis
diam-diam di belakang programmer-nya.

## 13. Pengembangan 11: garasi pribadi dan modifikasi mendalam

Ide dari screenshot garasi v0.9.0: **garasi di dalam menu adalah garasi
pribadi, berisi sparepart yang dibeli di bengkel di mode Jelajah.** Jadi
alur ekonominya berubah jadi nyata: beli part di bengkel Jelajah, part masuk
inventaris garasi pribadi, lalu pasang/lepas di garasi menu. Garasi menu
bukan toko. Beli sekali, tidak wajib beli berulang.

Idin lalu menulis sendiri ide tambahan fitur modifikasi yang lengkap:
velg dan ban banyak desain (racing, mesh, deep dish, rally) dengan warna
velg dan kaliper, ukuran velg dan ketebalan ban; body kit modular per
bagian (bumper depan/belakang, side skirt, kap mesin, spoiler, diffuser),
bukan satu paket; tinggi suspensi dan kemiringan roda gaya stance, dengan
setelan ekstrem yang mengurangi grip; neon kolong, warna lampu, ujung
knalpot, kaca film bertingkat; editor stiker bebas posisi/ukuran/sudut/
warna per panel kap/pintu/atap/bumper dengan lapisan dan preset livery
pemain. Upgrade performa: mesin bertahap, turbo dan ECU, transmisi
akselerasi lawan kecepatan, ban grip/drift/rally, suspensi dan rem, nitro
kekuatan lawan durasi. Tuning yang bisa diatur pemain dengan tombol Setelan
Awal. Dan aturan dampaknya: stat KECEPATAN, AKSELERASI, HANDLING, GRIP, REM,
NITRO ditampilkan sebelum membeli, ada indikator perbandingan, setiap
upgrade punya kompromi supaya tidak ada satu mobil terbaik di semua hal,
preview part sebelum uang dipotong, bandingkan sebelum/sesudah, preset
Street/Drift/Police Chase, part dibatasi per mobil supaya tiap mobil tetap
punya karakter. Catatannya sendiri yang paling penting: lebih baik sedikit
part yang kelihatan jelas dan terasa efeknya, daripada banyak pilihan yang
semuanya cuma beda angka.

Source pengembangan 11 disiapkan dari ide itu, lalu Idin mengerjakannya:
save v7, toko sparepart di bengkel, Garasi Pribadi, velg, body kit, stance,
neon, performa, stat dan pratinjau, stiker, tuning dan preset. **338 tes
lulus** (288 lama + 50 baru), termasuk dari zip yang diekstrak ulang.
Laporannya jujur soal yang belum dicek: belum dikompilasi di Unity, belum
dites di HP, posisi velg/body kit/knalpot/stiker 3D belum disetel pada model
mobil asli karena model tidak ada di source, angka balancing masih sementara.

Perintahnya: pahami dulu, masukkan ke patch, jangan build dulu, biar nanti
sekalian sama assets mobil. Patch masuk project, semua unlock tetap terbuka,
audio utuh, zip masuk `pengembangan11/`.

## 14. Lima mobil buatan Idin sendiri

Bersamaan dengan pengembangan 11, source khusus mobil baru disiapkan
terpisah supaya patch-nya tidak bentrok kode: placeholder dulu, README
menjelaskan mobil apa saja yang perlu dibuat, spesifikasi GLB ringan dan
tekstur PBR ringan, bisa livery. Idin menentukan: setidaknya 5 mobil saja
dulu.

Hasilnya lima mobil GLB buatannya: **Kencana Saga** (Street Tuner),
**Banteng V8** (Muscle V8), **Arjuna Hyper** (Hypercar), **Rimba Rally**
(Rally AWD), dan **Senja Drift** (Drift Spec). Masing-masing sekitar
22–24 ribu segitiga, ukuran sesuai target selisih di bawah 4%, roda terpisah
dengan nama node yang diminta, nama material sesuai tabel, livery fiksi.
Dia juga memperbaiki bug loader: kalau GLB sudah ada tapi sambungan belum
dipasang, mobil tidak jatuh ke model dasar, tetap pakai placeholder. Menu
Unity buatannya memasang sambungan Car.cs dan Bootstrap otomatis dengan
backup file asli. Laporannya tetap jujur: belum dites di Unity atau HP, kode
C# belum dikompilasi, model dibuat lewat kode bukan dipahat di Blender,
tanpa normal map, detail masih sederhana.

Patch mobil baru dipasang setelah pengembangan 11, sambungannya dijalankan,
lalu lima mobil itu disambungkan sekalian ke menu Pilih Mobil dan save:
menu sekarang 14 mobil, save lama aman, semua unlock, dan mobil baru juga
tampil sebagai lawan AI.

## 15. Seluruh assets mobil masuk GitHub, lalu mobil sport elit

Atas perintah Idin, seluruh assets mobil yang ada dimasukkan dulu ke GitHub
folder `mobilbaru/`, biar pengembangan yang berkaitan dengan mobil tinggal
ambil dari sana dan mobil baru menyusul masuk folder yang sama. Isinya:
`model-game/` 11 GLB yang dipakai game, `koleksi/` 22 GLB koleksi CC-BY
beserta file lisensinya, `mobil-baru/` 5 GLB buatan Idin, zip patch mobil
baru, dan source mobil sport. Total assets awal 34 file terverifikasi.

Berikutnya dia menentukan arah mobil yang lebih besar: mobil-mobil sport
elit, yang bermerek, bentuknya seperti mobil aslinya. Daftarnya ditulis di
roadmap dan README source mobil sport: Bugatti Chiron/Divo, Lamborghini
Aventador SVJ/Huracan STO/Revuelto, Ferrari LaFerrari/SF90/F40, McLaren
P1/Senna/F1, Porsche 911 GT3 RS/Taycan Turbo GT, Nissan GT-R R35 Nismo,
Toyota Supra MK4/GR Supra, Mazda RX-7 FD, Honda NSX, Audi R8 V10,
Mercedes-AMG One/GT Black Series, BMW M4 CSL, Ford GT, Chevrolet Corvette
Z06, Dodge Viper ACR, Koenigsegg Jesko, Pagani Huayra, Aston Martin
Valkyrie. Katalog source-nya 28 mobil dengan gelombang pengerjaan.
Gelombang 1: Ferrari F40, Lamborghini Aventador SVJ, McLaren Senna, Toyota
Supra MK4, Mazda RX-7 FD. Source-nya sudah disiapkan dan link GitHub-nya
dikirim kepadanya. Patch mobil sport elit belum dikerjakan; itu pekerjaan
berikutnya.

Rencana setelah semua mobil jadi juga sudah dia tetapkan: perhitungan kelas
mobil. Setiap mobil punya kelas sendiri, ditentukan mobil mana yang paling
hebat, kecepatan standar tiap mobil beda-beda, maksimal upgrade tiap mobil
juga beda-beda. Berbarengan dengan itu akan dibuat menu baru bernama
**Showroom**. Pengerjaan mobil, perhitungan kelas, dan Showroom berjalan
bersamaan.

## 16. Build v0.9.1 dan kekonyolan yang wajib masuk dokumentasi

Pagi 31 Desember 2026 Idin memerintahkan build dulu patch-patch yang sudah
dikerjakan. Yang terpasang di project adalah pengembangan 11 dan mobil baru
5 GLB di atas v0.9.0; mobil sport elit source-nya baru disiapkan dan
patch-nya belum dikerjakan, jadi belum ikut build ini. Sambil menunggu, dia
main Mobile Legends lagi.

**v0.9.1** (158.784.379 byte, code 34, Drive
`1-vFv4zebsQTcLnTJSItW83JH1mxqH88G`) selesai dibangun tanpa QC, sertifikat
sama, save aman, APK dikirim di chat dan tidak ke GitHub sesuai perintahnya.
Vonis HP v0.9.1 masih menunggu dia install.

Dan sekarang bagian yang atas perintah Idin sendiri wajib masuk dokumentasi,
karena dokumentasi adalah perjalanan hidup programmer-nya ditambah
perjalanan game-nya. Kekonyolannya dicatat apa adanya:

- Pengembangan 8 dikerjakan sambil makan, satu tangan, karena coding itu
  soal otak dan taktis. *Ini idin dewa.*
- Pengembangan 10 dikerjakan sambil berak di WC pakai Acode, karena mules.
  Tiga konfigurasi type-check tetap 0 error dari WC.
- Kalimatnya sendiri yang merangkum semuanya: *tadi ngoding sambil makan
  sekarang sambil berak ini sangat realistis sebagai manusia.*
- Ngoding di Android enak, bisa sambil berak pakai Acode. Kantornya di mana
  saja.
- Dia menyebut dirinya programmer tampan, pria tampan yang sedang lanjut
  ngoding, dan bertanya keren gak gw. Jawabannya tetap sama: keren, dan
  buktinya bukan kata-kata, tapi gerbang demi gerbang yang tumbang.
- Sambil build berjalan, dia main Mobile Legends. Programmer-nya istirahat,
  build-nya yang kerja.

Game-nya realistis, programmer-nya juga realistis: makan, berak, main game,
ngoding jalan terus. Itu bukan gangguan dari perjalanan game ini. Itu
perjalanannya.

## 17. Keadaan saat catatan ini diperbarui

31 Desember 2026 pukul 06.51 WIB. Versi terakhir yang sudah dikirim dan
terverifikasi byte-nya di Drive adalah **v0.9.1** (158.784.379 byte, code 34),
berisi pengembangan 11 (modifikasi mendalam + garasi pribadi) dan mobil baru
5 GLB buatan Idin di atas v0.9.0. Vonis HP-nya menunggu. Roadmap fitur sudah
habis; fokus berikutnya struktur game, alur, isi, kemungkinan rombak map dan
UI/UX, mobil sport elit 28 mobil, perhitungan kelas mobil, dan menu
Showroom. Cloud sync, multiplayer, dan Play Store dibuang dari pengembangan
ini tetapi tetap tertulis di roadmap. Audio bunyi. Save aman dari versi ke
versi. Banner WEB DEVELOPER masih berdiri di start setiap arena, seperti
perintahnya sejak 29 Desember.

Perjalanan berikutnya akan ditambahkan ke catatan ini, bukan menggantikannya.

---

Karawang, 31 Desember 2026

&nbsp;

&nbsp;

___________________________

**Idin Iskandar, S.Kom**

Programmer Midnight Rush
