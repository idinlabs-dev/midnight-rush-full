# Midnight Rush — Backup Penuh Terstruktur

Backup seluruh projek game **Midnight Rush** karya **Idin Iskandar, S.Kom**.
Semua file pada tempatnya, cermin struktur projek — bukan arsip zip pecahan.
Repo pengembangan/patch harian ada di `idinlabs-dev/midnight-rush`;
repo ini (`midnight-rush-full`, privat) adalah backup penuhnya.

Snapshot: 31 Desember 2026, versi project 0.9.1 (version code 34)
+ patch belum dibuild: 28 mobil sport, Museum Mobil, remake realistis
5 mobil, sport10 gelombang 1.

## Struktur

| Folder | Isi |
|---|---|
| `project/` | Projek Unity 6000.7.1f1: `Assets/` (semua assets yang digunakan + seluruh assets objek: Models, MobilBaru, MobilSport, ArenaCikampek, MRReal, MRWorld, Tex, Audio, MRShaders, UI, OSM, Textures, Scripts), `ProjectSettings/`, `Packages/` |
| `dokumentasi/` | DOKUMENTASI.md (perjalanan projek), ROADMAP-TERBARU.md, BRIEF, semua laporan PATCH-* |
| `arsip-patch/` | Zip patch kenangan v0.3.9 sampai sport10 gelombang 1 |
| `source-pengembangan/` | Zip source per gerbang/pengembangan; source v0.3.0 dipecah 2 bagian karena >25MB (lihat BACA-DULU.txt di foldernya) |
| `audio/` | sound-pack (26 WAV), suara narrator (9 MP3), zip sound pack |
| `referensi/` | referensi-sheet, konsep, ekspektasi |
| `arena-cikampek/` | Objek 3D chunk GLB, katalog penempatan, citra satelit |
| `assets-mobil/` | Koleksi GLB mobil + lisensi CC-BY + yang ditolak |
| `assets-src/` | Sumber model CarConcept |
| `sport10-gelombang1/`, `remake-realistis/` | GLB mobile fallback + preview + sheet |
| `cadangan/` | Cadangan kecil antar-patch |
| `media/` | Video gameplay v0.5.0 |
| `tools/` | Script bantu (blender binary tidak ikut, unduh ulang) |
| `.github/workflows/` | Workflow build Android |

Rincian jumlah file + ukuran per folder: `MANIFEST-TERSTRUKTUR.txt`.

## Restore

1. Unduh/clone repo ini.
2. Buka folder `project/` dengan Unity **6000.7.1f1** (URP).
   Folder `Library/` tidak ikut backup, Unity membuatnya ulang saat import pertama.
3. Keystore signing ada di Google Drive folder **"Midnight Rush Keystore"**
   (tidak pernah di repo). Tanpa keystore itu APK hasil build tidak bisa
   menimpa instalasi lama / save tidak aman.
4. Build Android: IL2CPP ARM64, landscape, GLES3 — sudah diatur di ProjectSettings.

## Build di GitHub Actions

Workflow `.github/workflows/build-android.yml` (game-ci unity-builder)
membangun APK Android dan mengunggahnya sebagai artifact.
Signing memakai secrets `KEYSTORE_BASE64` / `KEYSTORE_PASSWORD` / `KEY_ALIAS`
dari keystore di Drive. Cara isi secrets + menjalankan manual: **CARA-BUILD.md**.

## Yang sengaja tidak ada di repo

- APK (hasil build jadi artifact Actions / Drive)
- Keystore + password (Drive + secrets)
- `project/Library` dan hasil build lokal (dibuat ulang Unity)
- Binary Blender 1,6GB (unduh ulang)
