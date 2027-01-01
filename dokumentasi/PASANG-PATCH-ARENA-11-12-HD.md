# PATCH — Arena Raja #11 (Senja Braga) & #12 (Sumbu Nusantara) HD

## Cara pasang (pilih salah satu)
- Memakai zip project penuh: ekstrak, buka folder `project/` di Unity 6000.7.1f1.
- Memakai zip patch: cadangkan dulu, ekstrak ke ROOT repo `midnight-rush-full`, pilih TIMPA.

Sesudah Unity selesai impor: klik kanan `Assets/Resources/ArenaRaja` > Reimport,
pastikan Console tanpa error merah, build APK, lalu duel Raja #11 dan #12 dari BLACKLIST.

## Isi perubahan
- #11: atlas 2048 foto (fasad kolonial, etalase, Gedung Merdeka, Masjid Raya, daun, lukisan),
  ruko 3D (pilaster, lis, kanopi, balkon besi, atap genteng), pohon berbatang, lampu dua lentera,
  kubah & menara bulat, ban/kerucut/bola batu 3D, jalan batu andesit + normal map, langit foto senja.
- #12: atlas 2048 foto, menara berlantai timbul + podium lobi, hutan berbatang 3D,
  Istana Garuda dengan tangga, kolom dan sayap melengkung, guardrail gelombang, bendera berkibar,
  tanah rumput + normal map (langit foto lama dipertahankan).
- C#: normal map jadi opsional (sebelumnya #11 dan #10 akan melempar "tekstur hilang: jalan_n"),
  kuatNyala #11 0.95 -> 0.55, versi importer 2 -> 3.
- Rute dan posisi objek (route.txt, layout.txt) TIDAK berubah.

## Membuat ulang
    pip install pillow numpy
    python3 tools/buat_arena_raja.py . 11 12

## Status pengujian (jujur)
- Generator dijalankan; pratinjau dari perender perangkat lunak (BUKAN screenshot game).
- BELUM dikompilasi/dibuka di Unity, belum build APK, belum dites di HP.
- Beban grafis naik. Perkiraan segitiga terburuk kualitas tinggi: #11 ±58 ribu (dulu ±7 ribu),
  #12 ±22 ribu. FPS dan RAM perlu diukur di HP.
- Gedung Merdeka: model tersedia, tetapi tata letak lama memang tidak menaruhnya di rute.
- Objek jauh/tipis (daun, Istana Garuda bagian atas) memakai foto berlapis, bukan model penuh.

## Sumber aset
- Material: ambientCG.com (CC0). Langit: polyhaven.com (CC0).
- tools/livery/hd_*.jpg: gambar dibuat dengan AI untuk patch ini.
- Peta: © OpenStreetMap contributors (ODbL).
