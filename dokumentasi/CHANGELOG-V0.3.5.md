# Midnight Rush v0.3.5 — Fix Mobil Kebalik 180°, Aspal Kota Cerah, Stat Dinamis & Polish HUD

Basis: `source-v031-untuk-gemini.zip` + seluruh fix `v0.3.4` (Genshin HD & Ramah RAM) + `v0.3.3` (Anti-Ghosting GLES3).

## Perbaikan Utama (P0 + P1 dari Review Video v0.3.4)
1. **P0 — Fix Arah Mobil Kebalik 180° di Semua Arena (`Car.cs`):**
   - Di video, `rally` (yaw `90f`) menghadap **ke depan** dengan benar, sedangkan 8 mobil lainnya (yaw `180f`) menghadap **ke belakang** (moncong ke kamera).
   - Diubah menjadi `baseYaw = modelKey == "rally" ? 90f : 0f;` → semua 9 mobil kini menghadap ke depan searah laju & kamera chase.
2. **P0 — Fix Aspal `Kota Cerah` Putih-Biru Pucat Polos (`Track.cs`, `DayLookFix.cs`):**
   - Material overlay `Marka` diganti dari `URP/Unlit` transparent (yang menutupi seluruh lebar aspal di GLES3) ke `Sprites/Default` dengan alpha blend bersih.
   - Warna dasar aspal `AspalBasah` & `roadCity` digelapkan ke abu-biru realistis agar tekstur aspal & marka jalan tajam terbaca.
3. **P1 — Stat `Pilih Mobil` Dinamis (`Game.cs`):**
   - Angka & bar 10 segmen (`Kecepatan`, `Akselerasi`, `Handling`, `Nitro`) kini berubah otomatis mengikuti `CarStats` tiap mobil yang dipilih.
4. **P1 — Bayangan Mobil & Kontras HUD (`ShadowTiers.cs`, `Game.cs`, `DayHudTheme.cs`):**
   - `ContactShadow` dipertegas (`0.42 → 0.64`) supaya mobil terasa napak aspal.
   - Tambah drop shadow gelap tipis di `hudSpeed`, `hudSpeedUnit`, dan `hudLap`.
   - Tombol `LANJUTKAN` di menu `JEDA` disamakan dengan tema emas Genshin, dan tombol `GAS`/`NITRO`/`REM` dibuat lebih solid (`alpha >= 0.92`).

## Langkah Tim
1. Timpa folder `project/` dari zip ini ke proyek **v0.3.1**.
2. Jalankan `ShaderKeeper.Run()` sekali di Unity 6 sebelum build APK.
3. Build APK & cek 4 arena di HP.
