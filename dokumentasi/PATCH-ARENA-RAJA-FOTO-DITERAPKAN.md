# PATCH — Arena Raja Foto #15–#12 (diterapkan, tidak dibuild)

- Patch: `midnight-rush-arena-raja-foto-fix.zip` (arsip `arsip-patch/`, SHA identik dengan kiriman).
- `PASANG-PATCH-ARENA-FOTO.md` dibaca dulu sebelum menerapkan. Isi jelas: ekstrak ke root repo timpa, hanya tekstur/geometri arena raja #15 Cipondoh, #14 Suryacipta, #13 Malioboro, #12 IKN; rute, posisi objek, panjang balap, AI, save tidak berubah. Diterapkan persis begitu (57 file: 35 timpa, 22 baru).
- Isi: atlas/jalan/tanah/langit tekstur foto 2048, normal map `jalan_n`/`tanah_n`, genangan `jalan_arm` (#15 & #13), geometri bundar lebih halus, pohon silang 3 bidang; kode `MRArenaRajaDunia` pasang normal/roughness, `MRArenaRajaImport` 2048 + linear `_n`/`_arm`, `MRArenaRajaDaftar` kilapJalan #15 0.34→0.6, kuatNyala #13 1.25→0.8. Diff kode aditif, tidak ada regresi.
- Tidak mundur: arena #15–#12 utuh, Jelajah Karawang versi foto tidak disentuh, urutan duel 15→1 + rate win tidak disentuh, bounty/polisi mati (`MRGerbangC.Aktif=false`), damage/modif body tetap mati, versi tetap v0.9.6 code39.
- Backup 35 file lama di `backup-sebelum-arena-raja-foto/`.
- Catatan patch: memori tekstur ±9 MB per arena yang dimainkan (naik dari ±1,3 MB), objek jauh tetap billboard, pratinjau bukan screenshot game, belum dites HP/FPS oleh pembuatnya.
- Sumber aset: ambientCG CC0, Poly Haven CC0, livery AI, peta © OpenStreetMap contributors (ODbL).
