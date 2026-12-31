# Midnight Rush — Brief, Arsitektur & Kebutuhan Aset
Dibuat 29 Des 2026 dari 8 gambar konsep Idin (folder `konsep/`).

## Target
Game balap mobil mobile landscape, visual realistis/semi-realistis HD ala NFS.
Bukan low-poly, bukan kartun, bukan kotak polos. UI Bahasa Indonesia.
Palet: hitam grafit, cyan elektrik, magenta. Merek mobil & sponsor orisinal.

## 1) Arsitektur teknis
- **Engine: Unity 6 (6000.7.1f1) + URP**, lisensi Personal gratis yang sudah aktif
  di VM ini, pipeline APK sudah terbukti 5 versi di proyek Karawang.
  Alasan: PBR + post-processing (bloom, ACES tonemapping, vignette, motion blur)
  matang di mobile; glTFast untuk impor .glb; IL2CPP ARM64 + ASTC.
- Semua perintah Unity lewat wrapper `~/workspace/karawang-game/unity-run.sh`
  (/dev/shm VM cuma 800MB < kebutuhan Unity 1GiB).
- Struktur proyek `~/workspace/midnight-rush/project/`:
  - `Assets/Scripts/` — Core (save, kualitas), Car (kontrol arcade, drift, nitro),
    Race (spline trek, AI lawan, posisi, lap, hasil), UI (menu, HUD, garasi),
    FX (asap ban, api knalpot, percikan, skid mark)
  - `Assets/Models/Cars/<kelas>/` — .glb + tekstur PBR per mobil
  - `Assets/Models/Arena/<arena>/` — trek, gedung, properti
  - `Assets/Textures/PBR/` — aspal, beton, logam (albedo/normal/roughness)
  - `Assets/UI/` — gambar konsep turunan untuk kartu menu/arena/mobil
- Fisika: kontroler arcade custom (bukan WheelCollider mentah): akselerasi,
  kemudi tergantung kecepatan, model drift (grip lateral turun saat rem+belok),
  nitro dengan FOV kick + api knalpot biru. Fixed timestep fisika.
- Save: JSON di persistentDataPath (koin, mobil terpilih, cat/livery, upgrade,
  kualitas grafik, rekor) — versi + tulis atomik.
- Layar: Splash → Menu Utama → Pilih Mode / Pilih Arena / Pilih Mobil /
  Garasi / Pengaturan → Balap (HUD) → Hasil & podium.

## 2) Strategi realistis tapi ringan di HP
- Tekstur ASTC + mipmaps; atlas untuk gedung/properti berulang.
- LOD mobil & gedung; jarak pandang + fog malam menyembunyikan ujung trek.
- Cahaya dinamis dibatasi: 1 directional/ambient + lampu emissive + halo sprite
  + fake light pool; reflection probe untuk cat mobil & aspal basah.
- Aspal basah: roughness rendah + normal map + streak pantulan neon (decal
  aditif memanjang) — kesan basah tanpa planar reflection mahal.
- Post: bloom terkontrol (lampu/sirine/neon), ACES, vignette; motion blur &
  chromatic aberration ringan hanya saat nitro (kualitas Tinggi).
- Opsi kualitas Tinggi/Sedang/Rendah: resolusi render, bayangan, post, partikel.
- Anggaran: trek terlihat ±200–350rb segitiga, draw call dijaga via instancing/
  batching properti berulang (lampu jalan, pembatas, gedung).

## 3) Kebutuhan aset realistis (kejujuran aset)
Yang SUDAH ada: 8 gambar konsep (acuan visual + bahan kartu UI).
Yang BELUM ada di aset Idin: model mobil 3D (audit 145 GLB Karawang = 0 kendaraan).

Kebutuhan per mobil (6 kelas: Street Tuner, Muscle V8, Hypercar, Rally AWD,
Track GT, Drift Spec), format .glb/.gltf:
- Bodi smooth subdiv ±30–60rb segitiga LOD0 (+LOD1/2), UV rapi
- Tekstur PBR 2048: albedo (livery/decal), normal (celah panel), roughness,
  metallic, emissive (lampu depan/belakang)
- Bagian terpisah: 4 roda (velg + ban + kaliper), kaca, interior siluet,
  spoiler, spion, diffuser, knalpot — supaya bisa ganti velg/spoiler di garasi
- Cat: material clearcoat/metalik, warna dasar bisa diganti, lapisan decal di atasnya

Kebutuhan per arena (Kota Neon, Jalan Tol, Pegunungan, Ngarai Gurun):
- Trek spline + aspal PBR (albedo/normal/roughness, marka, skid mark)
- Gedung bertekstur jendela + papan neon emissive / tebing-gunung bertekstur /
  pembatas beton-logam berreflektor, lampu jalan + halo
- Skybox/HDRI sesuai suasana (malam neon, blue hour tol, golden hour gunung)

Pipeline masuk aset: taruh .glb + tekstur di `Assets/Models/Cars/<kelas>/`
atau `Assets/Models/Arena/<arena>/`, beri nama `<nama>_albedo.png`,
`<nama>_normal.png`, `<nama>_roughness.png`, `<nama>_metallic.png`,
`<nama>_emissive.png`. Mobil baru = tambah 1 entri data (nama, kelas, stat,
harga) — layar pilih mobil & garasi membaca data itu.

Sumber aset tahap awal yang dicari Muse: model mobil PBR berlisensi bebas
(CC0/CC-BY, mis. glTF Sample Assets) + tekstur CC0 (ambientCG/Poly Haven),
diverifikasi lisensi + render preview-nya sebelum masuk game. Kalau kualitasnya
di bawah gambar konsep, dilaporkan apa adanya sebagai placeholder sementara —
tidak diam-diam diganti kotak/low-poly lalu disebut selesai.

## Tahapan
1. **Vertical slice**: 1 arena (Kota Neon) + 1 mobil (Street Tuner) playable
   landscape: menu, pilih arena/mobil, garasi cat, pengaturan kualitas,
   balap vs AI, HUD lengkap, hasil + koin tersimpan. APK terverifikasi.
2. Mobil 5 kelas lain + livery/velg/spoiler/neon kolong + upgrade performa.
3. Arena Jalan Tol + mode Kejaran Polisi (Heat, sirine).
4. Pegunungan (drift golden hour) + Ngarai Gurun + Duel 1v1 + podium penuh.
