# Midnight Rush — Perbaikan Mode Jelajah (tekstur foto)

## Cara pasang
1. Backup dulu folder `project/` (atau commit di git).
2. Ekstrak zip ini ke ROOT repo `midnight-rush-full` (folder yang berisi `project/`). Pilih "Timpa / Replace all".
3. Buka `project/` di Unity 6000.7.1f1. Unity akan mengimpor ulang tekstur Karawang (importer versi 2).
4. Play, tekan JELAJAH. Lalu build Android seperti biasa.

## Yang diubah (hanya mode Jelajah Karawang)
- Fasad toko, ruko, rumah, gedung, masjid, sekolah, mall, pasar, stasiun, gudang: foto fotorealistis.
- Genteng, seng, paving, aspal, tanah, rumput, sawah, air, rel, trotoar: tekstur foto.
- Pohon, semak, mobil parkir, motor, gerobak, pos satpam: cutout foto.
- Papan nama: teks tetap, ditambah tekstur cetak, sorot lampu, bingkai aluminium.
- Bentuk: mobil parkir 3D mengikuti siluet, tiang bulat, kubah halus, lis lantai, parapet, toren bulat, pohon 4 bidang.
- Langit panorama foto; pencahayaan per bidang; variasi tanah.
- Dinding/lantai/atap bengkel Jelajah: tekstur foto.
- Resolusi atlas naik 2048 -> 4096.

## Tidak diubah
Arena balap, fisika, tabrakan, data peta, save, model mobil pemain/traffic.
Tidak ada file di Resources/Models.

## Status uji (jujur)
- Kode C# dikompilasi di luar Unity: tidak ada error baru dibanding source asli.
- Generator kota asli dijalankan dengan data peta Karawang dan dirender di renderer tiruan.
- BELUM diuji di Unity Editor atau HP. Shader dan file Editor belum dikompilasi Unity.
- Segitiga sekitar daerah start naik kira-kira 57 rb -> 86 rb. Memori tekstur atlas naik sekitar 4x.
  Cek FPS di HP; kalau berat, turunkan 4096 -> 2048 di `Assets/Editor/MRKarawangImport.cs`.

## Sumber gambar
- Fasad, tanaman, kendaraan, gerobak, langit: gambar fotorealistis buatan AI (khusus untuk patch ini).
- Aspal, tanah, genteng, seng, paving, beton, kayu, logam, bata, kerikil: ambientCG (CC0).
- Sawah & air: foto Pexels (Pexels License) — Mikhail Nilov, Aedrian Salazar.
- Skrip penyusun atlas: `tools/karawang_foto/susun_foto.py`.
