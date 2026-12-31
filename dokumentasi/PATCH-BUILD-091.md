# Build v0.9.1 — Pengembangan 11 + Mobil Baru

Build perintah Idin 31 Des 2026 06:06 WIB ("sekarang build dulu aja patch
patch yg 3 gw kerjain tadi"), tanpa QC. Isi project saat build: v0.9.0
(Gerbang E + P9 + P10) + Pengembangan 11 (modifikasi mendalam + garasi
pribadi) + Mobil Baru (5 GLB buatan Idin, menu Pilih Mobil 14 mobil).
Mobil sport elit belum ada patch dari Idin (source baru disiapkan), jadi
belum masuk build ini.

- APK: `build/midnight-rush-v0.9.1.apk` — **158.784.379 byte**, versi
  **0.9.1 code 34** (aapt2 terverifikasi), arm64 IL2CPP, GLES3, ASTC.
- Drive: https://drive.google.com/file/d/1-vFv4zebsQTcLnTJSItW83JH1mxqH88G/view?usp=drivesdk
  — ukuran Drive terverifikasi persis 158784379.
- Cert SHA-256 `f9cef686…aeb` identik v0.9.0 (apksigner dua APK) — overlay,
  save aman. Keystore permanen, password tidak ditampilkan/dicommit.
- Build errors=0, warnings=83, durasi Unity 7 menit 4 detik. Lisensi
  Personal sempat lepas (exit 198), diaktifkan ulang gratis.
- Stripping tetap nyala (`m_StripUnusedVariants: 1`); global settings
  stripping mati tidak diterapkan.
- Versi dinaikkan di `BuildSetup.cs` 0.9.0/33 → 0.9.1/34.
- APK dikirim di chat, TIDAK ke GitHub (perintah Idin).

Verdict HP menunggu Idin install: modifikasi/garasi pribadi P11, 5 mobil
baru di Pilih Mobil + lawan AI, audio, unlock semua.
