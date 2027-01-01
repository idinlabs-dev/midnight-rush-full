Kamu mengerjakan AI musuh + sistem Blacklist untuk game mobile Midnight Rush (Unity, Android, HP RAM 4 GB).
Bahasa UI Bahasa Indonesia. Build hanya ketika Idin suruh build, kamu cukup patch + laporan.

LINK FILE YANG PERLU DI-FIX:
- Repo publik: https://github.com/idinlabs-dev/midnight-rush-full
- Roadmap: https://github.com/idinlabs-dev/midnight-rush-full/blob/main/dokumentasi/ROADMAP-TERBARU.md
- Data rival: project/Assets/Resources/ (rivals.json, rivals-penuh.json) di repo yang sama
- Arena sekarang hanya Cikampek-Purwakarta + Bukit Halimun yang sedang dibuat

TUGAS 1 — MUSUH KETINGGALAN JAUH MAKIN CEPAT (RUBBER BAND):
- Ketika musuh ketinggalan jauh dari pemain, mobilnya makin cepat: dari kecepatan normal naik bertahap mengikuti jarak ketinggalan
- Pas sudah dekat pemain beberapa meter, balik ke kecepatan normal
- Berlaku juga sebaliknya secukupnya: musuh yang terlalu jauh di depan tidak kabur tanpa batas
- Tujuan utama biar game seru, lawan terlalu easy bikin bosen
- Naiknya halus, tidak teleport, tidak kecepatan mustahil, tikungan tetap masuk akal
- Angka jarak + kenaikan speed dituning, tulis di laporan

TUGAS 2 — BLACKLIST TIAP RAJA SKILL TINGGI:
- Setiap level joki/raja punya kemampuan balap tingkat tinggi, kecepatan mobil tiap raja beda
- Tiap raja punya skill balapnya masing-masing: spesialis grip, drift, top speed, agresif, hairpin, tanah becek, dsb
- Raja 3 sampai 1 level dewa, kecepatan mobilnya sudah terkunci upgrade (max upgrade)
- User harus upgrade mobilnya biar sanggup, biar merasa "belum sanggup nih mobil gw harus upgrade", sistem uang kepakai
- Raja 1 paling jago: rasio menang user 99% lawan raja 1 99%, yang menentukan skill + mobilnya
- Raja 2 sampai raja paling awal: perkirakan rasio menang user lawan joki tiap level, makin awal makin mudah dimenangkan, tulis tabelnya di laporan
- Raja pertama Mr. Idin The Dragon: kalahkan dia membuka Dragon March
- Kekalahan dari raja tidak mengunci progres, user bisa balap cari uang lalu coba lagi

ATURAN:
- Stat mobil dari perhitungan kelas yang sedang dikerjakan, jangan angka karangan lepas
- Save lama jangan error, kerusakan mobil mati, modifikasi body tidak ada
- Laporan jujur: tabel rasio menang 15 raja, angka rubber band, yang sudah dicek, yang belum dites HP
- Hasil: patch zip + LAPORAN.md
