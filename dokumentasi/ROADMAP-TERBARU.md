# Midnight Rush — Roadmap Pengembangan v0.5.1 → v0.6.0+

Catatan rencana pengembangan lanjutan dari basis **`midnight-rush-v0.5.0-realistis`** (Unity 6 `6000.7.1f1`, URP, Input System `6.7.0`, target Android landscape).

---

## 0. Status Saat Ini (`v0.5.0-realistis`)

Yang sudah jalan di tes APK Android (`2248489.mp4`):
- **Menu, Pilih Arena, & Pilih Mobil** dengan lantai basah reflektif, aksen UI cyan, dan *framing* mobil **Toro Wedge** (`BALIK ARAH MOBIL` tersedia).
- **4 Arena GLB + tekstur PBR foto** (`MRWorld` + `MRGlb`, zero external importer):
  - `Arena 0` — **Kota Neon** (678 KB): aspal basah reflektif, neon, penonton, gantry `MIDNIGHT RUSH`, billboard `WEB DEVELOPER`.
  - `Arena 1` — **Jalan Tol** (1,6 MB): tol lebar, rambu `PUSAT KOTA → BANDARA`, gedung kota, akselerasi mulus hingga 224+ km/j.
  - `Arena 2` — **Pegunungan** (2,8 MB): sunset pesisir, pepohonan & palem, tebing batu.
  - `Arena 3` — **Ngarai Gurun** (6,9 MB): tebing merah, langit cerah, bersih tanpa debu berlebihan, jalan tanpa crash OOM.
- **Perbaikan tabrakan dinding (`Game.cs`, `CollideWithTrack`)** terbukti di HP: laju tidak lagi macet di dinding (turun sementara lalu pulih cepat).

---

## 1. Poles Cepat Sebelum Fitur Baru (`v0.5.1`)

Perbaikan kecil, dampak visual langsung besar:
- [ ] **Contact / Blob Shadow di bawah tiap mobil**  
  Tambahkan satu *quad* oval gelap semi-transparan di kolong mobil pemain & rival agar mobil di arena terang (**Pegunungan** & **Ngarai Gurun**) tidak terlihat "mengambang".
- [ ] **Panel gelap di belakang minimap**  
  Tambahkan background `rgba(6, 12, 24, 0.55)` pada kotak minimap in-race supaya jendela gedung dan papan neon tidak tembus di belakang garis biru trek.
- [ ] **Scrim gelap bawah pada kartu `PILIH ARENA`**  
  Tingkatkan kontras teks subtitle biru muda pada kartu **Ngarai Gurun** (`Batu merah • 3,2 km`) dan **Pegunungan** (`Sunset pesisir • 3,0 km`).
- [ ] **Kilap cat mobil di layar `PILIH MOBIL` (Showroom)**  
  Tambahkan sedikit *specular / rim highlight* di `ShowroomStage` supaya bodi mobil tidak terlihat *matte* dibandingkan saat balapan.
- [ ] **Rapikan `MRWorld.LateUpdate()`**  
  Panggil `ApplyGlobals()` dan `SetGlobalTexture("_MRW_SkyTex", ...)` hanya saat kamera balap baru aktif atau arena berubah (bukan tiap frame).
- [ ] **Cek varian GLES3 & RAM Arena 3**  
  Pantau log `[MR_WORLD]` dan penggunaan memori di HP RAM 3–4 GB karena `arena3.glb.bytes` berukuran **6,9 MB**.

---

## 2. Visi Fitur Baru (Ala *Most Wanted* Mobile)

Target pengalaman pemain:
1. **Cutscene in-engine** sebelum balap & tiap misi bos (tegang, ringan, tanpa video MP4).
2. **Garasi / Bengkel fisik** yang bisa dimasuki mobil langsung dari jalanan.
3. **Mode `JELAJAH` (Free Roam)** untuk keliling kota ramai & perkampungan tanpa harus balap.
4. **Misi Bounty & Kejaran Polisi** (Heat Level, kejar-kejaran, bar `EVADE` / `BUSTED`).
5. **Blacklist / Raja 1–15** dengan syarat *bounty*, duel 1v1, dan hadiah koin / mobil bos.

---

## 3. Roadmap Bertahap

### Fase 1 — Cutscene Ringan, Mode `JELAJAH`, & Garasi Bengkel (`v0.6.0-alpha`)
*Tujuan: rasa "hidup" dan dramatis paling cepat terasa tanpa membebani RAM.*

- [ ] **Sistem Cutscene In-Engine (`MRCutscene.cs`)**
  - Memanfaatkan `MRRaceCamera` (tanpa file video MP4 agar APK tetap ramping).
  - Gerakan kamera preset (3–4 detik): *low-angle* knalpot → *orbit* bodi → *pan* ke mobil rival.
  - Tambah *letterbox* hitam tipis atas-bawah + judul misi/nama Raja + tombol **`LEWATI`** (*skip*).
- [ ] **Mode `JELAJAH` (Free Roam) di `Kota Neon`**
  - Tambah tombol **`JELAJAH`** di menu utama.
  - Nonaktifkan hitungan lap/posisi/finish; biarkan pemain bebas keliling peta dengan kecepatan bebas.
  - Aktifkan beberapa mobil *traffic* santai yang jalan di jalur masing-masing (pakai basis AI ringan tanpa fisika berat).
- [ ] **Garasi / Bengkel *Drive-In* Pertama**
  - Tempatkan 1 bangunan bengkel di pinggir jalan **Kota Neon**.
  - Tambah *trigger zone* bercahaya cyan + pintu *rolling door*.
  - Saat mobil masuk dan melambat/berhenti → kamera geser mulus ke tampilan `PILIH MOBIL` / cat / upgrade, lalu keluar lagi langsung ke jalanan.
- [ ] **Sistem Koin, Beli, & Kunci Mobil**
  - Hubungkan koin pemain (`PlayerPrefs` / JSON atomik) dengan status *locked/unlocked* mobil di layar `PILIH MOBIL`.
  - Simpan progres aman secara atomik (contoh: `save.json` dengan *write temp → rename*).

### Fase 2 — Vertical Slice: Raja #15 + Bounty + Polisi Heat 1 (`v0.6.0-beta`)
*Tujuan: buktikan 1 siklus penuh "Most Wanted" seru dan stabil di HP sebelum menggandakan ke 15 bos.*

- [ ] **Data Rival (`Resources/MRWorld/rivals.json`)**
  Skema minimal per Raja:
  ```json
  {
    "rank": 15,
    "name": "Raka",
    "alias": "ASPAL BASAH",
    "carModel": "stuttgart_s",
    "colorHex": "#00E5FF",
    "arena": 0,
    "reqWins": 2,
    "reqBounty": 5000,
    "rewardCoins": 15000
  }
  ```
- [ ] **Prasyarat & Duel Raja #15**
  - Selesaikan 2 balapan/misi kecil + kumpulkan `5.000` *bounty* → tantangan Raja #15 terbuka.
  - Cutscene *face-off* singkat (dua mobil berhadapan di *start line* + lampu menyala + kartu nama Raja).
  - Menang duel 1v1 → hadiah koin besar + *unlock* progres ke Raja berikutnya (opsional: peluang dapat mobil bos).
- [ ] **Kejaran Polisi & Bounty (Mulai Heat 1 dulu)**
  - Reuse basis mobil `Car.cs` + *rig* sirine merah-biru berkedip bergantian + SFX sirine.
  - **Heat 1**: 1–2 unit polisi mengejar & mencoba memepet dari belakang/samping.
  - Tambah HUD kejaran: `HEAT LEVEL`, total `BOUNTY` sesi ini, status **`TERKEJAR` / `KABUR`** + timer `COOLDOWN`.
  - Masuk zona sembunyi / bengkel saat *cooldown* → lolos, *bounty* masuk ke total progres.

### Fase 3 — Perluas Polisi (Heat 2–3) & Raja #14 → #1 (`v0.6.0`)
- [ ] **Heat 2**: AI polisi lebih agresif (*side-swipe*, coba *block*) + *bar* `BUSTED` saat mobil terjepit/diam terlalu lama di dekat polisi.
- [ ] **Heat 3**: *Roadblock* (barikade beton/mobil polisi di ruas jalan) yang bisa diterobos atau dihindari lewat bahu jalan.
- [ ] **Lengkapi 15 Raja di `rivals.json`**: variasi arena (*Kota Neon*, *Jalan Tol*, *Pegunungan*, *Ngarai Gurun*), livery warna unik, tingkat kesulitan AI bertahap, dan cutscene singkat tiap bos.
- [ ] **Papan Peringkat / Daftar Raja (Blacklist UI)** dengan tampilan portrait/ikon mobil, status `TERKALAHKAN` / `TERBUKA` / `TERKUNCI`, dan progress bar *bounty*.

### Fase 4 — Free Roam Multi-Distrik: Kota ↔ Tol ↔ Perkampungan (`v0.7.0+`)
*Tujuan: dunia terasa luas tanpa bikin HP Android RAM 3–4 GB crash OOM.*

- [ ] **Distrik Modular (bukan 1 GLB raksasa)**
  - Pecah peta menjadi sektor terpisah:
    - `distrik_kota` (*Kota Neon* + bengkel + gang)
    - `distrik_tol` (*Jalan Tol* penghubung)
    - `distrik_kampung` (*Perkampungan* — jalan kecil, warung/rumah, tikungan sempit)
- [ ] **Gerbang / Terowongan Transisi (Streaming Ringan)**
  - Gunakan terowongan atau jembatan pendek sebagai titik *unload* distrik lama dan *load* distrik baru di belakang layar.
  - Jaga ukuran tiap file `.glb.bytes` distrik idealnya **≤ 2–3 MB** agar alokasi RAM tetap aman.
- [ ] **Aktivitas di Free Roam**
  - Titik mulai misi/balapan langsung di jalan (*floating beacon* cyan).
  - Garasi bengkel tersebar di beberapa distrik sebagai *safe house* & tempat modifikasi.
  - *Speed trap* / radar kecepatan di jalan tol untuk tambahan koin & *bounty*.

---

## 4. Aturan Teknis Penting (Android / Unity 6)

- **Input**: Tetap gunakan **Input System baru (`6.7.0`)** + kontrol tombol sentuh layar. Hindari mencampur kode `Input.GetAxis`/`Input.GetKey` lama.
- **Shader**: Semua shader baru wajib URP `HLSLPROGRAM` + `Core.hlsl` dan harus dites di perangkat **GLES3** selain Vulkan.
- **Aset & Memori**:
  - Pertahankan `mesh.UploadMeshData(true)` pada mesh statis `MRWorld`.
  - Pastikan semua shader di `Resources/MRShaders/` tidak di-*strip* saat build IL2CPP release.
  - Hindari file video cutscene MP4; prioritaskan cutscene *in-engine* berbasis timeline kamera.
- **Backup & Uji**: Selalu backup project atau commit Git sebelum naik versi. Uji di APK sungguhan pada satu siklus fitur sebelum menambah konten baru.

---

## 5. Checklist Urutan Eksekusi Terdekat

1. Terapkan poles cepat **`v0.5.1`** (*blob shadow*, background minimap, scrim kartu arena, kilap showroom).
2. Buat **`MRCutscene.cs`** + tombol **`LEWATI`** untuk pembuka balap.
3. Tambah tombol **`JELAJAH`** di *Kota Neon* + 1 bangunan **Garasi Bengkel *drive-in***.
4. Tambah **`rivals.json`** (Raja #15 dulu) + **Polisi Heat 1** sebagai *vertical slice*.
5. Tes APK di HP → perbaiki *tuning* kecepatan polisi & feel cutscene → baru lanjut ke Raja #14–#1 dan distrik **Perkampungan**.

---

## 6. Catatan Integrasi & Status Dokumen

Dokumen ini mempertahankan roadmap asli di bagian 0–5 dan menambahkan masukan serta ide pengembangan di bagian 6–15. Status “sudah jalan” pada bagian asli berasal dari catatan pemilik proyek, bukan verifikasi ulang kode atau APK. Semua checkbox tambahan merupakan rencana, bukan fitur yang dinyatakan selesai.

- **Acuan pengalaman:** ketegangan kejaran, progres rival, dan kebebasan berkendara seperti Most Wanted; identitas, karakter, aset, musik, dan nama tetap orisinal Midnight Rush.
- **Cara pengerjaan:** pemilik mengimplementasikan secara manual; dokumen ini catatan desain dan prioritas, bukan prompt untuk AI.
- **Batas pengembangan:** kerusakan bodi saat bertabrakan dengan rival atau polisi masuk tahap lanjutan, bukan syarat peluncuran mode bounty pertama.
- **Angka sementara:** syarat Raja #15 pada bagian asli tetap menjadi rancangan awal. Angka lain perlu dituning melalui tes; tidak dianggap harga atau aturan final.
- **Aturan ekonomi yang disarankan:** koin adalah uang belanja; bounty adalah skor progres yang tidak dibelanjakan. Hadiah koin dari kejaran dihitung terpisah, bukan menukar atau mengurangi total bounty.
- **Aturan bengkel yang disarankan:** saat aktif dikejar, bengkel bukan tombol lolos instan. Masuk safe house hanya setelah lepas deteksi; penyelesaian cooldown tetap harus terpenuhi.
- **Catatan memori:** ukuran GLB di disk bukan ukuran RAM saat berjalan. Target ukuran bagian asli adalah pedoman kemasan, bukan jaminan aman; ukur tekstur terurai, mesh, buffer, dan puncak memori saat transisi.

## 7. Tambahan Poles Visual Day 1 — Sebelum Fitur Baru

Masukan ini berdasarkan enam cuplikan frame rekaman; rasa kontrol, FPS, audio, dan penyebab teknis artefak belum diverifikasi.

- [ ] **Artefak bidang putih di bawah rival:** telusuri material/tekstur/transparansi bidang yang terlihat; hilangkan bidang putih sebelum memasang contact shadow. Jangan sekadar menutupinya dengan bayangan lain.
- [ ] **Mobil terasa menempel pada jalan:** contact shadow lembut di pemain dan rival, terutama Pegunungan dan Ngarai Gurun; cek posisi roda terhadap permukaan dan pencahayaan mobil.
- [ ] **Identitas rival:** variasikan warna, livery, velg, atau model agar tidak identik dengan pemain. Model sama tetap boleh jika identitas visualnya jelas berbeda.
- [ ] **Thumbnail pilihan mobil:** tampilkan konfigurasi/model yang benar; audit kartu yang terlihat memakai gambar berulang.
- [ ] **Teks showroom:** cek teks kecepatan yang terpotong, rapikan deskripsi Toro Wedge, dan beri ruang antar statistik. Bedakan satuan kecepatan dan waktu akselerasi secara konsisten.
- [ ] **Minimap:** panel gelap, titik lawan berbeda warna, simbol pemain paling menonjol; gunakan bentuk/ikon selain warna agar mudah dibaca.
- [ ] **Countdown:** posisikan sedikit lebih tinggi agar mobil di tengah tetap terlihat.
- [ ] **Jalan Tol:** bila targetnya suasana malam, gelapkan langit dan tambahkan kabut jarak jauh biru/ungu tipis; variasikan siluet/pola gedung.
- [ ] **Pegunungan & Gurun:** variasi tekstur aspal, detail tepi jalan, dan warna hangat secukupnya. Debu tidak boleh mengaburkan jalan atau bertentangan dengan target gurun yang bersih.

## 8. Siklus Permainan & Progres Karier

```text
Jelajah → Pilih balapan / kontrak kejaran / tantangan
                     ↓
          Koin + kemenangan + bounty sah
                     ↓
      Bengkel → pilih mobil → upgrade / modifikasi
                     ↓
        Syarat rival terpenuhi → duel Raja
                     ↓
   Menang → hadiah + rival berikutnya / distrik baru
                     ↓
                Kembali jelajah
```

- [ ] **Pembuka karier:** pemain mendapat mobil awal layak pakai, tutorial singkat, lalu dua kegiatan dasar sebelum tantangan rival pertama.
- [ ] **Motivasi cerita:** pendatang baru naik reputasi di balap jalanan sambil menghadapi tekanan polisi; gunakan karakter orisinal, bukan menyalin tokoh Most Wanted.
- [ ] **Papan karier:** tampilkan syarat kemenangan, bounty, dan milestone secara terpisah; pemain tahu persis kenapa duel terkunci.
- [ ] **Rival berbeda karakter:** spesialis grip, drift, top speed, atau balap agresif; mobil/livery dan dialog singkat mendukung identitasnya.
- [ ] **Pengungkapan progres:** buka aktivitas bertahap; jangan tampilkan semua mode terkunci sekaligus pada menit pertama.
- [ ] **Hadiah rival yang adil:** utamakan hadiah pasti atau token mobil bos. Kartu hadiah tersembunyi boleh menjadi bonus opsional, bukan satu-satunya cara memperoleh mobil penting.
- [ ] **Endgame:** rematch rival, tantangan kelas mobil, rekor pribadi, dan kontrak sulit setelah Raja #1; tidak harus langsung menambah dunia baru.

## 9. Polisi, Heat, Bounty, & Risiko

### 9.1 Status Kejaran yang Jelas

```text
AMAN → TERDETEKSI → DIKEJAR → LEPAS DETEKSI / COOLDOWN → LOLOS
                       ↑                ↓
                       └── TERDETEKSI LAGI

DIKEJAR → terjepit / berhenti dekat polisi → bar BUSTED penuh → TERTANGKAP
```

- [ ] **Mulai kecil:** Heat 1 berisi 1–2 pengejar; buktikan pengejaran, lolos, tertangkap, dan hadiah bekerja sebelum menambah unit.
- [ ] **Peran polisi:** pengejar belakang, interceptor yang memotong jalur, dan roadblock; aktifkan bertahap sesuai heat.
- [ ] **Heat 2–3:** agresivitas dan koordinasi meningkat, bukan hanya kecepatan tak masuk akal atau jumlah unit berlebihan.
- [ ] **Roadblock adil:** terlihat cukup awal, punya celah/alternatif rute, tidak muncul mendadak di depan mobil.
- [ ] **Spawn wajar:** polisi masuk dari jalan penghubung atau posisi di luar pandangan; hindari teleport di depan pemain.
- [ ] **Cooldown:** dimulai setelah polisi kehilangan deteksi; terdeteksi lagi mengembalikan kejaran. Tampilkan alasan status berubah.
- [ ] **Busted:** bar naik saat mobil tertahan dekat polisi, turun saat berhasil menjauh. Jangan menghukum pemain hanya karena pelan saat menikung.
- [ ] **Heat per mobil:** simpan tingkat perhatian polisi per kendaraan sebagai fitur lanjutan. Bedakan heat pengejaran aktif dengan heat tersimpan.
- [ ] **Cat/livery & ganti mobil:** dapat membantu mengurangi heat tersimpan setelah lolos, bukan menghapus kejaran aktif secara ajaib.
- [ ] **Pursuit breaker:** objek lingkungan tertentu yang menghambat polisi; mulai dari sedikit objek dengan animasi sederhana dan posisi yang jelas.

### 9.2 Bounty & Penyelesaian Sesi

- [ ] Bounty sesi diperoleh dari durasi kejaran, milestone, roadblock, dan unit polisi yang dinonaktifkan; hindari memberi skor besar berulang dari objek yang sama.
- [ ] Bounty sesi menjadi total karier setelah lolos; definisikan jelas apa yang hilang ketika tertangkap.
- [ ] Hadiah koin kejaran terpisah dari bounty karier. UI hasil menampilkan keduanya agar pemain tidak mengira bounty adalah saldo belanja.
- [ ] Saat tertangkap, hilangkan hadiah sesi yang belum diamankan dan kenakan denda terbatas; jangan menyita semua progres karier.
- [ ] Tunda impound permanen. Jika memakai impound strike, selalu sediakan jalan pemulihan dan kendaraan yang bisa dipakai.

## 10. Misi & Aktivitas Tambahan

### Prioritas Awal
- [ ] **Sprint:** balap titik A ke B, melengkapi circuit yang sudah direncanakan.
- [ ] **Checkpoint / Time Trial:** capai checkpoint sebelum waktu habis; bonus untuk sisa waktu dengan batas maksimum.
- [ ] **Speedtrap:** capai kecepatan target pada radar; versi lanjutan menggabungkan beberapa radar dalam satu rute.
- [ ] **Kontrak kejaran:** bertahan selama durasi target lalu lolos; menembus roadblock; mencapai tempat tujuan lalu menghilang dari deteksi.
- [ ] **Milestone polisi:** nonaktifkan beberapa unit, hindari penangkapan, atau lolos dari heat tertentu; kemenangan tetap membutuhkan keluar dari kejaran.

### Setelah Siklus Utama Stabil
- [ ] **Drift target:** skor dari sudut, kecepatan, dan kesinambungan drift; benturan memutus combo. Jangan memberi skor saat sekadar berputar di tempat.
- [ ] **Duel rival / drag:** tantangan singkat dengan aturan start dan kelas mobil yang jelas.
- [ ] **Kurir berisiko:** antar paket dalam batas waktu, pilih jalur cepat yang ramai atau jalur lebih aman. Tidak wajib selalu melibatkan polisi.
- [ ] **Balapan kru:** rangkaian event kecil dengan tema distrik dan lawan berulang.
- [ ] **Tantangan bersih:** finish dengan sedikit benturan atau mempertahankan kecepatan rata-rata; jadikan alternatif bagi pemain yang tidak suka menabrak.
- [ ] **Kontrak bergilir offline:** daftar kegiatan berdasarkan progres atau jumlah sesi. Jika berbasis tanggal lokal, terima bahwa jam perangkat bisa diubah; jangan menganggapnya anti-cheat.
- [ ] **Rekor pribadi & hantu:** mulai dari rekor waktu lokal; ghost replay baru setelah format rekaman stabil.

## 11. Bengkel, Modifikasi, & Tuning Mobil

### Performa
- [ ] **Mesin:** akselerasi dan tenaga; **turbo/transmisi:** karakter dorongan dan rentang kecepatan; **ban:** grip; **rem:** pengereman; **nitro:** kapasitas/dorongan.
- [ ] Mulai dari beberapa tingkat upgrade: Stok → Jalanan → Pro → Balap; jumlah tingkat final mengikuti hasil balancing.
- [ ] Tampilkan efek sebelum membeli, harga, dan statistik sebelum/sesudah. Hindari semua bar statistik naik maksimum bersamaan.
- [ ] Pertahankan karakter tiap mobil: mobil murah yang dimodifikasi tetap punya kegunaan, tidak semuanya berubah menjadi mobil identik.
- [ ] Tuning opsional: grip vs drift, akselerasi vs top speed, nitro kuat vs tahan lama. Sertakan tombol reset dan preset mudah dipahami.

### Visual
- [ ] Cat solid, metallic, matte dengan material yang tetap punya respons cahaya; matte bukan berarti tanpa tekstur/detail.
- [ ] Livery preset orisinal, pilihan warna aksen, dan nomor balap; editor stiker bebas masuk pengembangan jauh setelah preset stabil.
- [ ] Velg, spoiler, tint kaca, neon kolong, dan body kit terbatas sesuai dukungan model.
- [ ] Preview putar mobil, pencahayaan showroom, bandingkan sebelum/sesudah, dan konfirmasi pembelian.
- [ ] Simpan konfigurasi per mobil; thumbnail dan mobil di lintasan mengikuti konfigurasi yang sama.
- [ ] Livery rival/bos punya identitas sendiri; jangan mengandalkan warna bodi saja.

## 12. Ekonomi & Penyimpanan Progres

- [ ] **Satu mata uang belanja:** koin. Bounty adalah skor progres, bukan mata uang kedua; Rep tambahan belum perlu bila fungsinya sama.
- [ ] **Pendapatan:** finish balap, bonus kemenangan pertama, kontrak, duel bos, dan kejaran yang berhasil diselesaikan.
- [ ] **Pengeluaran:** mobil, upgrade, cat/livery, part visual, serta denda terbatas. Biaya repair baru aktif saat sistem damage siap.
- [ ] Tentukan target jumlah balapan untuk membeli upgrade pertama/mobil kedua, lalu turunkan harga dari pendapatan rata-rata hasil tes; jangan menetapkan kenaikan eksponensial tanpa mengukur grind.
- [ ] Replay tetap memberi pendapatan yang berguna; bonus pertama lebih besar, bukan satu-satunya sumber uang layak.
- [ ] Pemain yang kalah tetap punya jalan menghasilkan uang dan mobil yang bisa digunakan; hindari soft-lock karena denda atau repair.
- [ ] Bonus mengemudi bersih dan near miss boleh ada, tetapi jangan membayar tanpa batas untuk aksi berulang di tempat yang sama.
- [ ] Hindari ekonomi bertumpuk: jangan sekaligus mengenakan repair mahal, denda besar, dan biaya tebus kendaraan pada satu kegagalan.
- [ ] Jangan tambahkan premium currency, energi, gacha, atau monetisasi sebelum ekonomi inti terbukti seru; semuanya di luar cakupan awal.
- [ ] **Save atomik & berversi:** saldo, mobil, upgrade, bounty, progres rival, konfigurasi, dan pengaturan; sertakan backup serta migrasi saat format berubah.
- [ ] **Export/import save:** validasi versi dan data, minta konfirmasi sebelum menimpa. Cloud sync adalah fitur terpisah yang butuh rancangan akun/layanan, bukan otomatis dari save lokal.
- [ ] Saat tes balancing, catat koin masuk/keluar, waktu tiap event, tingkat kemenangan, dan jarak menuju upgrade berikutnya.

## 13. Dunia Hidup, Audio, & Kenyamanan Mobile

- [ ] Traffic punya jalur dan kecepatan bervariasi, berhenti/bergerak wajar; batasi jumlah aktif sesuai perangkat.
- [ ] Titik kegiatan, bengkel, safe house, landmark, dan jalan alternatif terlihat jelas di peta.
- [ ] Variasi suasana distrik: kepadatan kota, tol cepat, kampung sempit, pegunungan teknis; kualitas lebih penting daripada luas kosong.
- [ ] Audio mesin mengikuti beban/RPM, decit ban, nitro, benturan, ambience kota, dan sirine sesuai jarak.
- [ ] Radio polisi singkat memberi informasi situasi, bukan terus mengulang kalimat yang sama; pakai rekaman/suara yang hak penggunaannya jelas.
- [ ] Kamera mengejar stabil, sedikit perubahan FOV saat cepat/nitro, dan shake terbatas; sediakan opsi mengurangi shake/motion blur.
- [ ] Haptic opsional untuk benturan dan nitro; hindari getaran terus-menerus.
- [ ] Kontrol dapat diatur: ukuran/posisi tombol, sensitivitas, tombol vs tilt, auto-gas opsional, dan dukungan multitouch gas + setir + nitro.
- [ ] Preset Hemat / Seimbang / HD, target 30 FPS stabil dahulu; 60 FPS opsional untuk perangkat mampu.
- [ ] Pause/interupsi aplikasi aman; kembali dari latar belakang tidak membuat pemain langsung tertangkap atau kehilangan save.
- [ ] Menu hasil: waktu, posisi, bonus, bounty, koin, dan alasan gagal; tombol ulangi atau kembali jelajah jelas.

## 14. Kerusakan Bodi — Pengembangan Lanjutan

Kerusakan berasal dari benturan dengan rival, polisi, dan lingkungan. Tidak menjadi prasyarat versi pertama bounty/polisi. Mulai dari visual; pengaruh ke handling/performa menjadi opsi terpisah setelah diuji.

- [ ] **Ringan:** goresan sesuai area benturan dan percikan api singkat.
- [ ] **Sedang:** kaca retak, bumper/kap bergeser atau mesh varian penyok; bagian mobil tetap terbaca.
- [ ] **Berat:** varian bagian rusak/lepas dengan lifetime terbatas; batasi jumlah objek fisika aktif dan gunakan pooling.
- [ ] Pisahkan area kerusakan depan, belakang, kiri, kanan; jangan memunculkan retak/penyok di sisi yang tidak terkena.
- [ ] Ukur benturan dari kecepatan relatif dan arah kontak; gunakan ambang minimum serta jeda agar satu gesekan tidak dihitung berkali-kali.
- [ ] Asap mesin menunjukkan kondisi mesin, bukan otomatis setiap panel bodi penyok. Kebakaran/ledakan tidak wajib.
- [ ] Mesh deformasi dinamis penuh adalah eksperimen lanjut; mesh varian/part swap dapat menjadi tahap awal, bukan janji deformasi realistis penuh.
- [ ] Repair di bengkel atau titik drive-through: atur biaya, akses saat misi, dan cooldown; jangan menjadikan repair cara menghapus polisi aktif.
- [ ] Jika damage memengaruhi performa, sediakan mode ringan/visual saja dan batas penalti yang tidak membuat sesi mustahil diselesaikan.

## 15. Urutan Pelaksanaan & Gerbang Uji

### A — Selesaikan Poles v0.5.1
- [ ] Artefak putih, bayangan kolong, identitas rival, thumbnail, keterbacaan HUD/showroom.
- [ ] Uji semua arena di perangkat; jangan menganggap lolos di satu arena berarti semuanya aman.

### B — Fondasi v0.6.0-alpha
- [ ] Save berversi + ekonomi dasar + satu bengkel + jelajah Kota Neon + traffic terbatas.
- [ ] Cutscene singkat bisa dilewati, tidak mengambil alih kontrol terlalu lama.
- [ ] Uji beli/upgrade, keluar-masuk bengkel, restart aplikasi, dan pemulihan save.

### C — Vertical Slice v0.6.0-beta
- [ ] Satu kontrak kejaran, Heat 1, cooldown, busted, bounty sah, hadiah koin, dan duel Raja #15.
- [ ] Uji lolos, tertangkap, retry, pindah arena, dan aplikasi masuk latar belakang.
- [ ] Pastikan hadiah tidak dapat diklaim dua kali dan syarat rival terbaca benar.

### D — Perluasan v0.6.0
- [ ] Heat 2–3, roadblock, sprint/time trial, rival tambahan bertahap, dan livery preset.
- [ ] Jangan memproduksi 15 bos sebelum satu siklus terbukti seru dan stabil.

### E — v0.7.0+ dan Setelahnya
- [ ] Distrik modular, aktivitas jelajah lebih banyak, tuning, dan modifikasi part.
- [ ] Mulai prototype kerusakan bodi per area setelah gameplay inti stabil.
- [ ] Endgame, ghost, cloud sync, cuaca dinamis, dan multiplayer hanya kandidat jangka panjang, bukan kewajiban versi ini.

### Kriteria Lulus Tiap Tahap
- Tidak ada crash, kehilangan save, hadiah ganda, atau pemain terkunci tanpa kendaraan/uang pemulihan.
- Kontrol mobile tetap nyaman ketika beberapa tombol ditekan bersamaan.
- FPS, suhu, dan puncak RAM diukur pada perangkat target, termasuk saat transisi distrik dan kejaran ramai.
- Kualitas visual realistis tetap dipertahankan lewat model, PBR, livery, pencahayaan, dan detail lingkungan; optimasi tidak otomatis berarti mengubah gaya menjadi low-poly polos.
- Pemain paham tujuan berikutnya, alasan gagal, hadiah, dan cara kembali mencoba.

## Catatan Rust (keputusan Idin, 31 Des 2026 01:07 WIB)
Game tetap Unity C#. Bila pada pengembangan berikutnya ada bagian yang perlu Rust
(mis. AI polisi Heat 2–3, simulasi traffic distrik, fisika berat), Muse wajib
menuliskan kebutuhan itu di README.md source pengembangan yang diberikan ke Idin:
bagian apa, kenapa Rust, dan jalurnya native plugin .so Android dipanggil dari C#
lewat FFI. Tanpa kebutuhan nyata, jangan dipaksakan.

## Keputusan Idin 31 Des 2026 03:44 WIB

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

## Ide Idin 31 Des 2026 05:26 WIB (vonis HP v0.9.0)
- Garasi di dalam menu = garasi pribadi, berisi sparepart yang dibeli di
  bengkel di mode Jelajah.

## Ide Idin 31 Des 2026 05:30 WIB — Modifikasi mendalam
Garasi menu = garasi pribadi isi sparepart dari bengkel Jelajah (ide 05:26).
Modifikasi tampilan: velg/ban (desain, warna velg+kaliper, ukuran, ketebalan),
body kit modular per bagian (bumper depan/belakang, side skirt, kap, spoiler,
diffuser), tinggi suspensi + camber stance (ekstrem kurangi grip), lampu/neon
kolong/knalpot/kaca film, editor stiker bebas (posisi/ukuran/sudut/warna,
per panel kap/pintu/atap/bumper, lapisan, preset livery pemain).
Upgrade performa: mesin, turbo+ECU, transmisi akselerasi vs kecepatan,
ban grip/drift/rally, suspensi+rem, nitro kekuatan vs durasi.
Tuning pemain + tombol Setelan Awal. Dampak: stat sebelum beli (KECEPATAN,
AKSELERASI, HANDLING, GRIP, REM, NITRO), indikator +/-, kompromi tiap upgrade,
preview sebelum bayar, bandingkan sebelum/sesudah, preset Street/Drift/Police
Chase, part dibatasi per mobil. Progres: part dibuka dari balapan/misi/bounty,
part langka hadiah, harga+syarat+stat jelas, jangan wajib beli berulang.
Urutan: Tahap 1 velg/body kit/spoiler/neon/livery + upgrade inti + preview/stat;
Tahap 2 editor stiker bebas + tuning + preset; lanjutan kerusakan bodi.
Catatan: sedikit part yang kelihatan + terasa efeknya lebih baik daripada
banyak pilihan beda angka saja.

## Mobil sport elit berikutnya (Idin 31 Des 2026 06:00 WIB)
Mobil sport bermerek, bentuk seperti mobil aslinya. Daftar kerja:
- Bugatti Chiron / Divo
- Lamborghini Aventador SVJ / Huracan STO / Revuelto
- Ferrari LaFerrari / SF90 / F40
- McLaren P1 / Senna / F1
- Porsche 911 GT3 RS / Taycan Turbo GT
- Nissan GT-R R35 Nismo
- Toyota Supra MK4 / GR Supra
- Mazda RX-7 FD
- Honda NSX
- Audi R8 V10
- Mercedes-AMG One / GT Black Series
- BMW M4 CSL
- Ford GT
- Chevrolet Corvette Z06
- Dodge Viper ACR
- Koenigsegg Jesko
- Pagani Huayra
- Aston Martin Valkyrie
Catatan: bentuk mengikuti mobil asli; nama tampil di game tetap fiksi
(keputusan merek/logo final di Idin sebelum rilis publik).

## Perhitungan kelas mobil (Idin 31 Des 2026 06:04 WIB)
Setelah semua mobil jadi: hitung kelas tiap mobil, tentukan mobil paling hebat,
kecepatan standar tiap mobil beda-beda, maksimal upgrade tiap mobil beda-beda.
Balancing per mobil, bukan satu angka untuk semua.

## Menu Showroom (Idin 31 Des 2026 06:05 WIB)
Menu baru bernama SHOWROOM, dikerjakan berbarengan dengan pembuatan mobil sport
elit + perhitungan kelas mobil.

## Day 3 fokus (Idin 31 Des 2026 16:06 WIB)
1. Memperbaiki kendaraan (remake realistis 5 mobil sendiri, sport elit kemungkinan dibuat ulang)
2. Memperbaiki fitur modifikasi mobil
3. Masih difikirkan setelah 1-2 selesai, ide dadakan biasanya muncul sendiri.

## Mobil sport elit FINAL 10 (Idin 31 Des 2026 17:27 WIB)
28 mobil sport DIHAPUS dari rencana patch. Ganti 10 mobil sport terbaru saja,
yang klasik dibuang. Source gelombang 1 lama (F40/SVJ/Senna/Supra MK4/RX-7 FD)
tidak dipakai lagi. 28 mobil lama masih terpasang di patch game saat ini;
penghapusan dari game menyusul perintah Idin berikutnya.

Gelombang 1 (source: source-remake-sport10-gelombang1.zip):
1. Lamborghini Revuelto
2. Ferrari SF90
3. Bugatti Chiron
4. McLaren Senna
5. Porsche 911 GT3 RS

Gelombang 2:
6. Lamborghini Huracan STO
7. Mercedes-AMG One
8. Aston Martin Valkyrie
9. Koenigsegg Jesko
10. Pagani Huayra

## Mobil Dragon March + Raja Mr. Idin The Dragon (Idin 31 Des 2026 18:39 WIB)
- Mobil tambahan: Dragon March.
- Hanya bisa digunakan user setelah mengalahkan raja pertama.
- Raja pertama: Mr. Idin The Dragon, kemampuan balap tinggi.
- Dragon March super cepat: kecepatan tanpa upgrade setara max upgrade mobil di bawahnya.
- Angka pastinya ditentukan nanti di pengembangan perhitungan kelas mobil:
  tiap mobil punya batasan kecepatan sendiri, kecepatan standar beda,
  maksimal upgrade beda.
- Setelah Dragon March di tangan user, speed-nya bertambah sesuai modifikasi user.

## Keputusan Idin 1 Jan 2027 09:33 WIB — Mobil default + mobil beli
- Mobil default user utama ditentukan di pengembangan berikutnya, speed biasa saja.
- Selain mobil gratis dari mengalahkan raja Blacklist, user juga akan ada mobil tambahan untuk dibeli.
- Harga disesuaikan nanti. Mobil yang bisa dibeli: mobil brand terkenal.
- Mobil raja Blacklist tidak bisa dibeli, terbuka jika raja kalah (09:28 WIB).
