# Midnight Rush v0.3.0 — Day Look + 4 Arena + 9 Mobil Asli + QC Player

Tanggal: 29 Des 2026. APK: `build/midnight-rush-v0.3.0.apk`, **71.667.724 byte**,
`com.idin.midnightrush`, versionName 0.3.0, versionCode 6, arm64-v8a, IL2CPP,
certificate SHA-256 `f9cef686…aeb` — **identik v0.2.2** (overlay, save aman).
Build errors=0. Belum diupload — parent yang upload Drive + kirim bukti.

## Yang berubah dari v0.2.2

- **Neon gelap dibuang total.** NightLookFix dihapus, day look sore cerah
  (DayLookFix Lovable), HUD netral oranye, emisi dunia 0, bloom threshold 1.3.
- **4 arena semua terbuka, bisa dimainkan 2 lap lawan AI:** Kota Senja
  1.312 m, Jalan Tol 3.074 m, Pegunungan 2.919 m naik-turun, Ngarai Gurun
  2.842 m. Pilih Arena tanpa TERKUNCI/SEGERA, pilihan tersimpan, minimap
  per trek. Banner WEB DEVELOPER Idin di start **keempat** arena, menghadap
  grid, terbaca tidak terbalik (terlihat di screenshot start tiap arena).
- **9 mobil bentuk aslinya (GLB CC BY 4.0), semua terbuka, dipakai pemain
  DAN lawan:** Veloce Rosso = Ferrari F40 (Black Snow), Bavaria GT = BMW M4
  Competition (RES1N), Stuttgart S = Mercedes SLR McLaren (Car2022), Albion
  Aero = McLaren F1 LM (No Limits), Toro Wedge = Lamborghini Huracán EVO
  (Galaxy Car Showroom), Alsace Royale = Lamborghini Veneno (Jonrss,
  pengganti Bugatti yang belum ketemu bersih), Street Tuner = Nissan Skyline
  R34 GT-R (Lexyc16), Rally = Mitsubishi Lancer Evo IX (Ilya), Drift =
  Nissan Silvia S13 (bagged_ls). Atribusi tampil di Pengaturan.
  Lawan di grid: Veloce Rosso + Toro Wedge + Rally (beda mobil, stat AI
  mengikuti mobilnya). Sistem colok: `Resources/Models/<kelas>.glb`.
  Model dinormalisasi skala di Blender, decimate ≤±70k tris.
- **PBR semua objek:** PbrLibrary 25 permukaan (albedo+normal+mask
  prosedural tileable, URP/Lit, keyword _NORMALMAP/_METALLICSPECGLOSSMAP),
  material flat diganti/dipasangi map saat balap mulai, warna asli
  dipertahankan. Audit `[MR_PBR] flat=0 OK` di keempat arena.
- **Bayangan:** ShadowTiers (jarak 110 m, 4 cascade, 2048 di tier atas,
  kekuatan 0.82) + contact shadow blob di bawah pemain & semua lawan.
- **Debu:** TireDust — kepulan debu coklat di Ngarai Gurun (selalu, ikut
  kecepatan) dan bahu Pegunungan; aspal hanya asap ban saat drift.
- **AUTOPLAY cheat:** tombol HUD, mobil menyetir sendiri ikut spline fisika
  asli sampai finis (posisi/koin tercatat), sentuhan kontrol = MANUAL
  sementara 2,5 detik lalu autoplay lanjut lagi, status terlihat di HUD.
- Kamera medium + POV kokpit setir/tangan jaket balap dipertahankan
  (mata kokpit dimundurkan, model mobil pemain disembunyikan saat POV).
  Ikon karya Idin + splash tanpa logo Unity dipertahankan.

## Gerbang QC Player (sebelum APK)

Bot main sendiri di Linux standalone (Xvfb + llvmpipe OpenGLCore, kualitas
Mobile_RPAsset, renderScale dipaksa 1 karena FSR llvmpipe ghosting):
menu → garasi → pilih arena → pilih mobil (TORO WEDGE) → balap **semua
4 arena** pakai AUTOPLAY → kamera medium + kokpit → pause → finis 2 lap.
Hasil: **QC_LOLOS**, tidak stuck, semua finis. Screenshot 25 file di
`qc/v030/`, contact sheet `qc/v030-contact-sheet.png`, luma di
`qc/v030/luma.txt` (medium/start luma 27–80, putih meledak ≤3,7%).
Cek mata: terang normal sore, bukan neon gelap; mobil pemain Huracán +
lawan F40/Lancer terlihat beda bentuk aslinya; banner terbaca tiap arena;
debu terlihat di Gurun; HUD oranye netral; bayangan + contact shadow ada.
FlowTest **73 PASS FLOW_ALL_OK**, SimTest **SIM_ALL_OK**.

Adaptasi kode Lovable: ArenaLoader/SelectMenu/Minimap reflection-guessing
tidak dipasang; geometri arena + DayLook/DayHud di-wiring beneran ke
sistem balap lama (AI/lap/finis/koin/minimap/menu terbukti). Catatan
diskusi Lovable Chat v031 ditulis jadi kode sendiri (PbrLibrary,
ShadowTiers, TireDust, roster 9, autoplay manual-temp).

## Minus jujur

- FPS HP, rasa sentuh, shader Vulkan/GLES3, artefak ASTC **belum terbukti**
  (QC Linux software rendering). Tes HP sekali untuk itu.
- Kota Senja masih paling gelap (bayangan gedung, luma medium 27).
- Preview garasi/menu masih mobil dasar, bukan model kelas terpilih;
  model asli tampil saat balap.
- Roda sebagian model tidak berputar (node roda menyatu), livery decal
  lama bisa terlihat miring di bodi model baru.
- Alsace Royale memakai Veneno, bukan Bugatti (belum ada model bersih
  tanpa login; file `assets-mobil/ditolak/` tidak dipakai).
- Nama/logo merek asli ada di bodi model; nama di UI fiktif. Lisensi
  CC-BY model tidak memberi hak merek pabrikan — keputusan user.
