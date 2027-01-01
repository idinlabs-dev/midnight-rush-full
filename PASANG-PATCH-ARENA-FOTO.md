# PATCH — Arena Raja #15, #14, #13, #12: tekstur foto (bukan low poly polos)

## Cara pasang
1. Cadangkan / commit project dulu.
2. Ekstrak zip ini ke ROOT repo `midnight-rush-full` (folder yang berisi `project/`), pilih TIMPA.
3. Buka `project/` di Unity 6000.7.1f1. Tunggu impor ulang selesai (file .meta baru dibuat otomatis).
4. Console tidak boleh ada error merah. Build APK, lalu duel Raja 15, 14, 13, 12 dari BLACKLIST.

Kalau folder ArenaRaja pernah diimpor dan gambar terlihat lama: klik kanan `Assets/Resources/ArenaRaja` > Reimport.

## Isi perubahan
- atlas.png 2048: dinding, atap genteng, ruko, toko, gudang, kontainer, truk, andong, becak, pohon, gedung kaca dari gambar foto/livery.
- jalan.png 1024x2048 + jalan_n.png (normal map); jalan_arm.png (genangan mengkilap, #15 & #13).
- tanah.png 1024 + tanah_n.png; langit.png 2048x1024 dari foto langit.
- Geometri: bentuk bundar 3x lebih halus (LOD0), pohon silang 3 bidang, kelapa pohon foto utuh,
  menara mushola bundar, sisi atap pabrik ditutup, tebing IKN jadi gundukan tidak rata.
- C#: MRArenaRajaDunia.cs (pasang normal/roughness), MRArenaRajaImport.cs (2048, linear untuk _n/_arm),
  MRArenaRajaDaftar.cs (kilapJalan #15 0.34 -> 0.6, kuatNyala #13 1.25 -> 0.8).
- Rute, posisi objek (layout.txt), panjang balap, AI, dan save TIDAK berubah.

## Membuat ulang tekstur (opsional)
    pip install pillow numpy
    python3 tools/buat_arena_raja.py .

## Status pengujian (jujur)
- Uji logika bawaan (tools/uji-arena-raja): SEMUA LULUS.
- C# yang diubah dikompilasi terhadap DLL UnityEngine 6000.7.1 (tipe game & UnityEditor di-stub): 0 error.
- BELUM dibuka di Unity, belum di-build, belum dites di HP. FPS/RAM belum diukur.
- Gambar di arena-raja/pratinjau dibuat perender perangkat lunak, bukan screenshot game;
  cahaya, kabut, normal map, dan pantulan akan berbeda di Unity.
- Objek jauh (pohon, kendaraan andong/becak) tetap memakai bidang bergambar (billboard), bukan model 3D penuh.
- Perkiraan memori tekstur naik dari ±1,3 MB menjadi ±9 MB per arena (hanya arena yang dimainkan).

## Sumber aset
- Material foto: ambientCG.com (CC0). Langit: polyhaven.com (CC0).
- Gambar livery di tools/livery: dibuat dengan AI untuk patch ini.
- Peta: © OpenStreetMap contributors (ODbL).
