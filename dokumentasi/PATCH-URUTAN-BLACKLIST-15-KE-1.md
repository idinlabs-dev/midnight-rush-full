# Patch Urutan Blacklist 15 ke 1 — Midnight Rush

**Tidak dibuild.** Versi proyek tetap 0.9.6 code39.

## Koreksi urutan duel
Urutan duel Blacklist persis perintah Idin:
**15, 14, 13, 12, 11, 10, 9, 8, 7, 6, 5, 4, 3, 2, 1**

- Awal hanya Raja #15 Raka terbuka.
- Rank `r` terbuka sesudah rank `r+1` tumbang; alasan terkunci menyebut raja sebelumnya dalam urutan duel ("Kalahkan Raja #14 dulu" di kartu #13, dst).
- Mr. Idin THE DRAGON tetap Raja #1 terkuat level dewa, sekarang **terakhir** diduel. Kalahkan dia, Dragon March terbuka permanen.
- Papan Blacklist tampil urut duel: #15 di atas sampai #1 di bawah, gulung otomatis ke target berikutnya.
- Pengungkapan bertahap mengikuti urutan duel: yang sudah kalah, target sekarang, dan satu berikutnya (rank target − 1); sisanya siluet `???`.
- Pintu duel tunggal Gerbang C (`MRRaja`) juga dikunci syarat Raja #2 tumbang, jadi #1 tidak bisa diduel lebih awal lewat jalur mana pun.

## Tabel rasio menang persis, tidak digeser
| Rank | Raja | Rasio menang pemain |
|---:|---|---:|
| 15 | Raka | 91% |
| 14 | Dimas | 84% |
| 13 | Sinta | 78% |
| 12 | Bimo | 71% |
| 11 | Rian | 63% |
| 10 | Putri | 55% |
| 9 | Galih | 51% |
| 8 | Nadia | 43% |
| 7 | Fajar | 36% |
| 6 | Kirana | 30% |
| 5 | Yoga | 21% |
| 4 | Laras | 15% |
| 3 | Dewa | 9% |
| 2 | Rara | 5% |
| 1 | Mr. Idin THE DRAGON | 1% |

Nama, mobil, skill, tempo, rubber band, hadiah, dan peta mobil raja tidak berubah. Mobil tiap raja tetap tidak bisa dibeli dan terbuka permanen sesudah rajanya kalah.

## Save lama (migrasi v8 -> v9)
Identitas dan nomor raja tidak berubah, jadi progres per rank, rematch, mobil raja yang sudah terbuka, koin, upgrade, dan cat tetap persis — tidak ada rotasi array.
Save lama yang sudah mengalahkan raja mana pun di urutan lama (termasuk #1/#2) tidak dirampas: tanda kalah dan Dragon March tetap, rantai 15 -> 1 tetap bisa diselesaikan sampai semua tumbang tanpa soft-lock.
Migrasi hanya menyelaraskan dua tanda Mr. Idin (`idinTerkalahkan` dan `rajaTerkalahkan[0]`) supaya selalu sama, lalu versi save naik ke 9.

## File diubah (13)
- `project/Assets/Scripts/GerbangD/MRRajaPenuh.cs` — syarat urutan, pengungkapan, validasi reqWins sepanjang urutan duel
- `project/Assets/Scripts/GerbangD/MRKarierLanjut.cs` — target berikutnya 15 -> 1
- `project/Assets/Scripts/GerbangD/MRBlacklistPenuh.cs` — papan #15 di atas .. #1 di bawah, gulung ke target
- `project/Assets/Scripts/Blacklist/BootstrapBlacklist.cs` — `RankTerakhir`, teks lawan terakhir
- `project/Assets/Scripts/GerbangC/MRRaja.cs` — duel #1 wajib Raja #2 tumbang dulu
- `project/Assets/Scripts/GerbangB/MRSaveV2.cs` — save v9 + migrasi v8 -> v9
- `project/Assets/Scripts/Kelas/MRRajaIdin.cs`, `Garasi/MRDragonMarch.cs`, `GerbangC/BootstrapGerbangC.cs` — komentar urutan
- `project/Assets/Resources/GerbangD/rivals-penuh.json`, `GerbangC/rivals.json` — catatan + keahlian lawan terakhir
- `project/Assets/Resources/MobilSport/mobil-sport.json`, `Garasi/tentang-mobil.json` — teks penakluk Raja #1

Backup sebelum patch: `backup-sebelum-urutan-blacklist-15-ke-1/` (13 file).

## Verifikasi
- Simulasi aturan: urutan duel persis 15,14,13,12,11,10,9,8,7,6,5,4,3,2,1; hanya satu target terbuka tiap langkah; tabel nama/rasio persis; save lama #1+#2 sudah kalah lanjut 15..3 tanpa soft-lock; pengungkapan bertahap benar.
- JSON rival/mobil valid.
- Unity 6000.7.1f1 batchmode compile: exit 0, 0 error CS (lisensi Personal sempat lepas exit 198, diaktifkan ulang gratis sebelum compile). Bukan build APK.
- Belum dites HP karena belum build.

## Staging repo
`sinkron-repo-urutan-blacklist/zip-siap-upload/` — 1 zip berisi 13 file berubah terstruktur sesuai root repo `midnight-rush-full` (`project/...`) + laporan ini di `dokumentasi/`. Tanpa keystore/APK/password. Tinggal upload browser + ekstrak timpa ke root.
