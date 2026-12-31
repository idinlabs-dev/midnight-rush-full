# Midnight Rush v0.3.2 — Patch Gemini Terang

APK: `build/midnight-rush-v0.3.2.apk`, **70.318.364 byte**, `com.idin.midnightrush`
0.3.2 code 8, arm64 IL2CPP, GLES3 saja, build errors=0, certificate SHA-256
`f9cef686…aeb` identik v0.3.1 (apksigner, overlay, save aman). Belum diupload.

Patch Gemini ditimpa 5 dari 6 file (ShadowTiers, CarMaterials, ShaderKeeper,
ArenaDefs, DayLookFix) + ShaderKeeper.Run via SetupProject (material penjaga
`sprites_default` terbentuk). **Satu file sengaja tidak diterapkan apa adanya:**
`UniversalRenderPipelineGlobalSettings.asset` mematikan stripping varian shader
→ 16.896 varian, build ±5 jam + APK bengkak. Stripping dikembalikan ke v0.3.1;
penjaga varian ShaderKeeper tetap jalan. Backup asli: `backup-v031-prepatch/`.

QC: FlowTest FLOW_ALL_OK, SimTest SIM_ALL_OK, QC Player bot **QC_LOLOS**
(menu→garasi→pilih mobil→4 arena autoplay finis 2 lap, medium+kokpit+jeda),
25 screenshot `qc/v032/`, contact sheet `qc/v032-contact-sheet.png`, luma
`qc/v032/luma.txt`. Cek mata: terang biasa bukan neon gelap, Kota Senja medium
luma 54 (v0.3.1: 28), mobil tampil menu/garasi/pilih mobil, banner tampil di
start arena, tidak ada kotak hitam.

Minus jujur vs ekspektasi: belum fotorealistik NFS/Forza — saturasi/exposure
patch bikin warna terlalu jenuh kartun (langit cyan-kuning, gurun merah pekat,
gedung Kota kuning), lingkungan prosedural, kokpit cyan kasar, belum
polisi/Heat/refleksi basah/motion blur. FPS/touch/driver GLES HP belum terbukti
dari VM; tes HP sekali wajib. Lama build karena compile ulang ribuan varian
shader (cache ke-reset patch) di CPU VM kecil.
