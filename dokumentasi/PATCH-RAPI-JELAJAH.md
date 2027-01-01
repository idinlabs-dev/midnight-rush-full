# PATCH RAPI JELAJAH — 1 Jan 2027

Patch saja, tidak dibuild (tetap v0.9.5 code38).

## Masalah
Screenshot menu utama: tombol JELAJAH KARAWANG melayang di atas mobil, tidak jelas. Jelajah lama (Cikampek/Halimun) masih jadi isi tombol JELAJAH.

## Koreksi Idin
Jelajah lama diganti karena jelajah itu Karawang. Satu tombol JELAJAH di menu utama langsung masuk Jelajah Karawang. Tidak ada tombol JELAJAH KARAWANG terpisah/melayang, tidak ada jelajah lama.

## Perubahan
1. `Scripts/Karawang/BootstrapKarawang.cs` — tombol melayang JELAJAH KARAWANG + teks atribusi ODbL di panel menu utama dihapus.
2. `Scripts/Game.cs` — tombol menu JELAJAH sekarang langsung `StartKarawang` (sebelumnya StartJelajah Cikampek / StartJelajahHalimun sesuai arena).
3. `Scripts/GerbangC/BootstrapGerbangC.cs` — tombol JELAJAH di layar hasil duel menang sekarang `StartKarawang`, bukan jelajah lama.
4. Menu utama bersih sesuai desain: MULAI BALAP / JELAJAH / GARASI / PILIH ARENA / PENGATURAN / SHOWROOM, mobil kanan tanpa tombol melayang.

Fungsi jelajah lama (`StartJelajah`, `StartJelajahHalimun`) tidak lagi punya pintu masuk dari menu/hasil duel. Atribusi ODbL tetap tampil di HUD Karawang dan peta penuh.

Backup file yang diubah: `backup-sebelum-rapi-jelajah/` (Game.cs, BootstrapKarawang.cs, BootstrapGerbangC.cs).

## Verifikasi
Unity 6000.7.1f1 batchmode compile: exit 0, 0 error CS. Belum dites HP, menunggu perintah build.
