# Midnight Rush v0.3.0: Diagnosis "Dunia Kosong di Android GLES"

Catatan diskusi mode Chat. Tidak ada kode lengkap, hanya diagnosis, cara membuktikan, perbaikan konkret dan gerbang QC.

**Status kepastian:** belum ada logcat, jadi semua di bawah adalah hipotesis yang diurutkan dari gejala. Langkah 1 di bagian 2 (logcat satu sesi) kemungkinan besar langsung memastikan atau mencoret 3–4 kandidat teratas.

---

## 0. Membaca gejalanya

| Fakta | Artinya |
|---|---|
| HUD, minimap, kecepatan, fisika normal | Game loop, input, Rigidbody/WheelCollider dan uGUI jalan. Bukan crash, bukan masalah GPU total, bukan masalah kamera mati |
| Tanah coklat tampil | Ada objek yang dirender dengan benar. Hampir pasti objek/material yang **tersimpan sebagai aset di scene** (terrain/plane, materialnya ikut ter-build), atau warna fog/clear kamera. Pipeline URP di HP bekerja |
| Jalan tampil sebagai trapesium **hitam** "melayang" | Mesh jalan prosedural **dibuat dan digambar**, tapi materialnya rusak (tekstur hitam/kosong, varian lighting salah, atau NaN). "Melayang" karena bahu jalan, barrier, bayangan dan blend ke tanah tidak ada. "Potongan" bisa berarti pembangunan jalan berhenti di tengah |
| Mobil, gedung, barrier, banner tidak ada | Semua yang **dibuat/dimuat saat runtime setelah jalan** hilang |
| Showroom, garasi, preview pilih mobil kosong | Masalahnya bukan di arena. Ada sesuatu yang dipakai bersama: **pemuatan GLB mobil (glTFast)** dan/atau **material/tekstur PBR runtime** |
| v0.2.2 tampil di HP yang sama | HP mampu merender URP. v0.2.2 belum punya pemuatan GLB runtime, PBR prosedural runtime, atau material buatan kode sebanyak ini. Regresi ada di sistem baru v0.3.0 |
| Linux player (OpenGLCore, llvmpipe) tampil semua | Perbedaan Linux vs Android ada di: (a) **file StreamingAssets** (folder biasa di Linux, di dalam APK terkompresi di Android), (b) **kemampuan GPU** (llvmpipe GL 4.5 punya compute & async readback, presisi float penuh; GLES 3.x mobile tidak selalu), (c) **scripting backend** (Linux sering Mono, Android wajib IL2CPP arm64), (d) **Quality level/URP asset default per platform**, (e) setting/skrip build QC yang mungkin beda |
| Tidak ada laporan warna pink | Kemungkinan objek **tidak pernah dibuat**, atau shader tak didukung dibuang tanpa fallback. Shader yang ada tapi error biasanya tampil pink |

**Kesimpulan pola:** objek yang berasal dari aset scene tampil, sedangkan objek yang bergantung pada *pemuatan/pembuatan runtime* tidak ada. Ini mengarah ke **jalur runtime yang gagal khusus Android dan menghentikan rantai spawn**. Masalah murni shader/GPU lebih kecil kemungkinannya, kecuali untuk warna hitam jalan.

---

## 1. Kandidat penyebab, urut dari yang paling mungkin

Skor 1–5 = seberapa cocok dengan **semua** gejala (HUD normal, tanah tampil, jalan hitam, showroom kosong, v0.2.2 aman, Linux aman).

### #1 Pemuatan file runtime gagal di dalam APK: StreamingAssets / `file://` / Addressables (skor 5)
- **Mekanisme:** GLB mobil, gambar `banner_idin`, mungkin juga tekstur/tabel PBR dibaca dari `Application.streamingAssetsPath`. Di Linux itu folder biasa, jadi `File.ReadAllBytes`, `File.Exists` dan `"file://" + path` semua jalan. Di Android path-nya `jar:file:///data/app/.../base.apk!/assets/...`: `System.IO` gagal (`DirectoryNotFoundException` / `FileNotFoundException`), dan `"file://" + jar:file://...` jadi URL rusak. Kalau pakai Addressables: konten harus di-build **per platform**. Konten Linux tidak berlaku untuk Android, dan catalog Android bisa tidak ada di APK.
- **Kenapa cocok:** showroom, garasi dan preview kosong karena GLB tidak termuat. Gedung, barrier dan banner hilang kalau ArenaLoader melakukan `await` pada loader bersama (atau `throw` di tengah) setelah jalan dibangun, sehingga props, banner dan mobil tidak pernah di-spawn. HUD dan fisika tetap jalan karena tidak bergantung pada pemuatan ini. Tanah adalah aset scene. v0.2.2 tidak memuat file runtime. Linux punya folder fisik.
- **Yang kurang cocok:** warna hitam jalan perlu penjelasan tambahan (lihat #2/#3). Bisa juga karena tekstur jalan ikut dimuat dari file dan gagal, sehingga terpakai tekstur placeholder hitam.

### #2 Bake PBR runtime memakai fitur GPU yang tidak ada di GLES (skor 4, kalau bake-nya memang di runtime)
- **Mekanisme:** "PBR prosedural 25 permukaan" dibuat saat runtime lewat compute shader, `AsyncGPUReadback`, RenderTexture float/half (`ARGBHalf`, `RGBAFloat`) lalu `ReadPixels`, atau `Graphics.ConvertTexture`. llvmpipe (GL 4.5) mendukung semuanya. Banyak HP GLES 3.0/3.1 tidak: `SystemInfo.supportsComputeShaders` / `supportsAsyncGPUReadback` = false, atau format RT tidak bisa dibaca balik.
- **Akibat:** tekstur tetap hitam/tidak terinisialisasi, sehingga **jalan hitam**. Kalau ada gerbang "PBR siap" (event/callback), callback readback **tidak pernah dipanggil** dan spawn props/mobil/showroom yang menunggu material tidak pernah terjadi, tanpa exception sama sekali.
- **Kenapa cocok:** menjelaskan jalan hitam dan objek hilang sekaligus. Tidak terjadi di Linux. v0.2.2 tidak punya bake.

### #3 Shader tidak ada di build / `Shader.Find` null / varian tidak tersedia untuk GLES (skor 3.5)
- **Mekanisme A, `Shader.Find`:** material dibuat lewat `new Material(Shader.Find("..."))`. Shader yang tidak direferensikan aset mana pun dibuang dari build, `Shader.Find` mengembalikan `null`, lalu `new Material(null)` melempar `ArgumentNullException` dan rantai spawn berhenti. Shader yang rawan: MR_CarPaint, MR_SoftParticle, MR_ContactShadow, shader graph glTFast (`Shader Graphs/glTF-pbrMetallicRoughness` dan sejenisnya), `Universal Render Pipeline/Particles/Unlit`.
- **Mekanisme B, keyword tanpa varian:** material dibuat di kode lalu `EnableKeyword("_NORMALMAP")` dan sejenisnya, padahal varian itu sudah di-strip karena tidak ada aset material yang memakainya. Player memakai varian terdekat: bisa tanpa tekstur/normal yang benar, atau lighting rusak yang menghasilkan **hitam**.
- **Mekanisme C, shader tanpa subshader GLES:** shader buatan sendiri dengan `#pragma target 4.5`, `#pragma require compute/geometry`, `#pragma only_renderers d3d11 glcore vulkan`, atau `exclude_renderers gles3`. GLCore 4.5 di llvmpipe lolos, GLES 3.0 (target 3.5) tidak punya subshader, sehingga objek tidak digambar.
- **Kenapa Linux beda:** mekanisme A/B harusnya sama di kedua platform, **kecuali** build QC Linux dibuat dengan skrip atau setting berbeda (misalnya ShaderVariantCollection QC, Development Build, scene QC tambahan yang mereferensikan material). Mekanisme C memang beda per API. Wajib dicek apakah Linux & Android dibuat dari commit dan Build Profile yang sama.

### #4 IL2CPP / managed stripping / Burst AOT / plugin native arm64 (skor 3, naik ke 4.5 kalau Linux QC memakai Mono)
- **Mekanisme:** Android memakai IL2CPP arm64. glTFast (reflection, Burst jobs), Newtonsoft/JsonUtility pada tipe generik, atau decoder Draco/KTX (plugin native `.so`) bisa gagal: `MissingMethodException`, `ExecutionEngineException: ...no ahead of time (AOT) code was generated`, `DllNotFoundException: draco_unity` / `ktx_unity`, `TypeLoadException`. Pemuatan mobil gagal dan rantai spawn berhenti.
- **Kenapa cocok:** semua yang lewat glTFast/JSON hilang, sedangkan HUD dan fisika aman. Linux dengan Mono tidak terpengaruh.

### #5 Quality level / URP asset per tier berbeda di Android (skor 2.5)
- **Mekanisme:** ShadowTiers memakai URP asset per quality level. **Default quality level Android berbeda dari Standalone** (tanda centang hijau di Project Settings > Quality per platform). Asset/Renderer tier Android bisa: Opaque Layer Mask tidak mencakup layer Props/Cars/Banner, Rendering Path Forward+/Deferred yang bermasalah di GLES, Depth Priming + MSAA bermasalah di mobile, renderer feature "Render Objects" yang memfilter layer, atau GPU Resident Drawer aktif (butuh compute, di GLES seharusnya fallback, tapi pernah ada laporan objek hilang).
- **Kenapa cocok sebagian:** objek di layer tertentu hilang, sedangkan tanah dan jalan (layer Default) tampil. **Tapi** showroom kosong lebih cocok dengan #1/#4. Kalau #5, AI tetap ada secara fisik (lihat uji tabrak di bagian 2).

### #6 Presisi half / NaN di GPU mobile (skor 2, khusus warna hitam)
- Shader Graph dengan Graph Precision **Half**, `pow`/`normalize`/`sqrt` pada nilai ≤ 0, atau normal map prosedural dengan format/unpack salah, menghasilkan NaN. Mali/Adreno menggambar NaN sebagai **hitam**, sedangkan llvmpipe yang float penuh tampil benar. Posisi dunia dalam half (> 2048 m) membuat vertex rusak di arena panjang (Tol).
- Menjelaskan **jalan hitam**, tapi bukan hilangnya objek di showroom.

### #7 Bounds / frustum culling mesh prosedural (skor 1.5)
- `mesh.bounds` tidak di-`RecalculateBounds()` setelah vertex diisi, atau vertex digeser shader di luar bounds. Objek ter-cull. **Tapi** perilakunya sama di Linux, jadi tidak menjelaskan perbedaan platform. Tetap periksa sebagai higiene.

### #8 Mesh chunking / index 16-bit (skor 1)
- Mesh > 65 535 vertex dengan `IndexFormat.UInt16` dipotong/error. Perilakunya sama di Linux, jadi bukan penyebab beda platform. Satu-satunya hubungan: kalau chunk dibuat **gagal di tengah** karena exception lain, jalan menjadi "potongan".

### #9 ASTC (skor 1)
- Tekstur aset ASTC di HP tanpa dukungan ASTC tetap tampil karena Unity melakukan dekompresi software (lambat, ada warning). Yang bisa memutus rantai: `LoadRawTextureData` dengan format ASTC di runtime pada GPU tanpa ASTC, atau membuat `Texture2D` runtime dengan format yang tidak didukung (`RGBAFloat`, `RGBAHalf` + mipmap) sehingga exception. Kalau pun ini terjadi, sebenarnya masuk ke #2/#1.

### #10 glTFast Draco / meshopt / WebP / KTX (skor 1.5 sebagai penyebab beda platform)
- Kalau GLB memakai `KHR_draco_mesh_compression`, `EXT_meshopt_compression`, `EXT_texture_webp`, atau `KHR_texture_basisu`, paket decoder (`com.unity.cloud.draco`, `com.unity.cloud.ktx`) wajib ada. glTFast **tidak** men-decode WebP. Masalah ini biasanya **sama di Linux**. Beda platform hanya muncul kalau `.so` decoder untuk arm64 tidak ikut ke APK (lihat #4). Tetap periksa ekstensi GLB-nya: 9 model CC-BY dari internet sering memakai Draco.

### Kandidat lain yang perlu dicoret cepat
- **Occlusion culling baked dari v0.2.2** masih ada di scene dan menyembunyikan objek baru. Sama di Linux, jadi kecil kemungkinannya.
- **Batas memori/tekstur.** 25×3 tekstur 512² itu kecil, kecil kemungkinannya.
- **Shader Prewarm/Preload hang.** Akan terlihat di logcat sebagai stall.
- **Build Android lama di HP.** Pastikan versi di HP benar v0.3.0 (tampilkan nomor build di HUD).

---

## 2. Cara membuktikan: urutan paling hemat waktu

### Langkah 0: uji 5 menit tanpa build baru (di HP user)
1. **Tabrak tempat barrier/gedung seharusnya berada.** Kalau mobil **menabrak dinding tak terlihat**, objek ada tapi tidak digambar (arahnya #3C/#5/#6/#7). Kalau **tembus**, objek tidak pernah dibuat (arahnya #1/#2/#3A/#4).
2. **Minimap dan posisi balap:** ada titik AI dan posisi berubah (P3/8 dan sejenisnya)? Ada berarti AI ada tapi tidak terlihat. Tidak ada titik atau posisi selalu P1 berarti AI tidak di-spawn.
3. Catat **model HP + GPU** (Pengaturan > Tentang ponsel, atau `adb shell dumpsys SurfaceFlinger | grep GLES`).

### Langkah 1: satu sesi logcat (15 menit, Development Build)
Build: **Development Build** on, Player Settings > Stack Trace: Log/Warning/Error/Exception = *Script Only*, **Strict shader variant matching** on (Player Settings > Other Settings) supaya varian yang hilang muncul sebagai error + pink, bukan diam-diam.

```
adb logcat -c
adb logcat -v time Unity:V AndroidRuntime:E libEGL:V Adreno-GSL:V mali:V *:S > mr_v030.log
# mainkan: boot → showroom → garasi → pilih mobil → mulai balap Kota Senja 30 detik
grep -nE "Exception|Error|not supported|variant|Shader|GLSL|jar:file|file://|StreamingAssets|glTF|Draco|KTX|Dll|AOT|AsyncGPUReadback|Compute|RenderTexture|Texture format|ASTC|MR_" mr_v030.log
```

| Tanda di log | Kandidat |
|---|---|
| `DirectoryNotFoundException` / `FileNotFoundException` / `Could not find a part of the path "/jar:file:` / `UnityWebRequest ... Cannot connect to destination host` / URL `file://jar:file://` | **#1** |
| `Addressables`, `InvalidKeyException`, `Unable to load catalog`, `RemoteProviderException` | **#1** (Addressables tidak di-build untuk Android) |
| `AsyncGPUReadback is not supported`, `Compute shaders are not supported`, `Kernel ... not found`, `RenderTexture.Create failed: format unsupported`, `Texture creation failed. 'RGBAFloat' is not supported` / `ReadPixels was called to read pixels from system frame buffer` | **#2** |
| `ArgumentNullException: Value cannot be null. Parameter name: shader`, `Shader.Find`-related NRE, `Shader 'X' is not supported on this GPU`, `WARNING: Shader Unsupported:`, `variant <keywords> not found` (dari strict matching), `-------- GLSL error:` / `GLSL compilation failed` | **#3** |
| `ExecutionEngineException ... no ahead of time (AOT) code`, `MissingMethodException`, `TypeLoadException`, `DllNotFoundException: draco_unity` / `ktx_unity`, `Burst ... failed to load` | **#4** / #10 |
| `glTF ... unsupported extension KHR_draco_mesh_compression / EXT_texture_webp` | **#10** |
| Tidak ada error sama sekali | #2 versi "callback tidak pernah datang", #5, #6, #7. Lanjut ke Langkah 2 |

### Langkah 2: log diagnosis wajib (tambahkan sekali, dipakai seterusnya)
Saat boot:
```
[MR_DIAG] build=0.3.0+<commit> api=<SystemInfo.graphicsDeviceType> ver=<graphicsDeviceVersion> gpu=<graphicsDeviceName>
          compute=<supportsComputeShaders> asyncRB=<supportsAsyncGPUReadback> astc6x6=<SupportsTextureFormat(ASTC_6x6)>
          rgbaHalfRT=<SupportsRenderTextureFormat(ARGBHalf)> maxTex=<maxTextureSize>
          backend=<IL2CPP|Mono> quality=<QualitySettings.GetQualityLevel()>:<names[]> urp=<GraphicsSettings.currentRenderPipeline.name>
          renderer=<renderer data name> opaqueMask=<layer mask> path=<Forward|Forward+|Deferred> grd=<GPU Resident Drawer on/off>
          streamingAssets=<Application.streamingAssetsPath>
[MR_SHADER] name="Universal Render Pipeline/Lit" found=1 supported=1    // untuk SETIAP nama shader yang dipakai kode
```
Setelah tiap tahap load, lewat try/catch per tahap:
```
[MR_LOAD] stage=RoadBuild ok=1 ms=..  |  stage=PbrBake ok=0 err=...  |  stage=Props ok=.. count=..
[MR_LOAD] stage=CarGLB car=veloce_rosso ok=0 err=FileNotFound path=...
[MR_CENSUS] scene=Arena:KotaSenja renderers=812 enabled=812 inFrustum=230 isVisible=0 cars=0 banner=0 colliders=640
[MR_PROBE] obj=Props/Barrier_03 layer=Props mat=MR_ConcreteBarrier shader=... supported=1 bounds=(..) camMask=Everything
```
Arti cepat: `renderers` kecil dan `colliders` kecil berarti tidak dibuat (#1/#2/#4). `renderers` normal tapi `isVisible=0` berarti ter-cull atau tidak digambar (#3C/#5/#7). `isVisible>0` tapi tetap tak terlihat berarti NaN/alpha/depth (#6).

### Langkah 3: uji pembeda Linux vs Android (pilih yang paling murah dulu)

| Uji | Waktu | Jika hasilnya… |
|---|---|---|
| **APK yang sama dengan Graphics API = Vulkan saja** (HP mendukung Vulkan) | 20 min | Vulkan tampil berarti masalah GLES-spesifik (#2, #3C, #6). Vulkan juga kosong berarti bukan GPU (#1, #4, #5, #3A) |
| **Build Linux dengan IL2CPP** (bukan Mono) | 20 min | Linux IL2CPP ikut kosong berarti **#4** |
| **Cek isi APK** (lihat bawah) | 10 min | File GLB/banner/catalog tidak ada atau path salah berarti **#1** |
| **Bandingkan Build Profile/skrip QC** Linux vs Android (scene list, Always Included, Preloaded Shaders, SVC, Development Build, commit) | 10 min | Ada beda berarti #3A/B bisa jadi "khusus Android" |
| **Force quality level** ke tier yang sama dengan Linux lewat menu dev | 10 min | Tampil berarti **#5** |
| **Frame Debugger** via koneksi device (Dev Build + Autoconnect Profiler) | 20 min | Draw call props/mobil ada tapi hitam/kosong berarti #3/#6. Tidak ada draw call berarti tidak dibuat atau ter-cull |
| Android Emulator x86_64 | 30 min | Pelengkap saja. GPU emulator bukan GPU HP, jadi **bukan pengganti** HP nyata |

### Pemeriksaan isi APK/AAB
```
unzip -l MidnightRush.apk | grep -E "assets/|lib/arm64"      # APK = zip
# AAB: bundletool build-apks --bundle=MR.aab --output=MR.apks --mode=universal ; unzip MR.apks ; unzip -l universal.apk
```
- `assets/` (= StreamingAssets): ada `*.glb`, `banner_idin.png`, `aa/Android/catalog*.json` (kalau Addressables)? Nama/huruf besar-kecil sama persis dengan yang dipanggil kode (path di dalam APK **case-sensitive**).
- `lib/arm64-v8a/`: `libil2cpp.so`, `libunity.so`, dan **`libdraco_unity.so` / `libktx_unity.so`** kalau dipakai. Pastikan Target Architectures = ARM64.
- Shader di build: buka `assets/bin/Data/` dengan AssetStudio/UABEA dan cari objek Shader `MR_CarPaint`, `glTF-pbrMetallicRoughness`, dan seterusnya. Lebih mudah lewat **Editor.log setelah build** (`Compiling shader "X" pass ... variants`) atau **Build Report** (`Library/LastBuild.buildreport`, atau paket Project Auditor / Build Report Inspector): daftar shader + jumlah varian per API `gles3`.
- Grep kode: `Shader.Find(`, `File.ReadAllBytes(`, `File.Exists(`, `"file://"`, `streamingAssetsPath`, `AsyncGPUReadback`, `ComputeShader`, `RenderTextureFormat.ARGBHalf|ARGBFloat`, `TextureFormat.RGBAFloat|RGBAHalf`, `#pragma target 4.5`, `only_renderers`, `exclude_renderers`.

---

## 3. Perbaikan konkret per penyebab

### #1 Pemuatan file
- **Paling aman: hilangkan pemuatan runtime untuk konten inti.** Impor 9 GLB **di Editor** (glTFast punya ScriptedImporter: `.glb` di `Assets/` jadi prefab + mesh + material + tekstur aset). Referensikan prefab lewat `CarDef` ScriptableObject. Banner `banner_idin` dijadikan `Texture2D` aset yang direferensikan StartBanner/material. Dengan begitu shader, tekstur dan mesh ikut build secara otomatis.
- Kalau tetap runtime dari StreamingAssets: pakai `UnityWebRequest.Get(Path.Combine(Application.streamingAssetsPath, rel))` **tanpa** menambah `file://` (di Android path sudah `jar:file://`). Untuk glTFast: `GltfImport.Load(uri)` dengan path itu. Jangan pakai `System.IO` di Android.
- Kalau Addressables: build konten **per target** di skrip build (Build Addressables untuk Android sebelum BuildPlayer), periksa `assets/aa/` di APK, catalog lokal.
- **Jangan biarkan satu kegagalan menghentikan semua.** Setiap tahap ArenaLoader/Showroom: try/catch + timeout 10 detik, lalu fallback (mobil placeholder kotak berwarna, tekstur abu PBR default) + `[MR_LOAD] FAIL`. Lebih baik dunia jelek tapi lengkap daripada kosong.

### #2 Bake PBR
- **Pindahkan bake ke Editor** (PbrTextureBaker): hasil PNG jadi aset, importer Android ASTC (albedo 6×6 sRGB, normal 5×5 tipe Normal map, mask 8×8 linear), material `MR_<Id>.mat` disimpan sebagai aset dan direferensikan `PbrLibraryAsset`. Runtime tidak membuat tekstur sama sekali.
- Kalau runtime wajib: generator CPU (`Texture2D(512,512,TextureFormat.RGBA32,true,linear)` + `SetPixels32` + `Apply(true, true)`). Cek `SystemInfo.IsFormatSupported(GraphicsFormat, FormatUsage.Sample)` sebelum membuat tekstur. Jangan pakai compute/`AsyncGPUReadback`/RT float. Kalau ada jalur GPU, gerbangi dengan `supportsComputeShaders && supportsAsyncGPUReadback`, beri fallback CPU, dan pasang **timeout** pada event "PBR siap".

### #3 Shader & varian
- **Nol `Shader.Find` untuk konten.** Semua material jadi aset (25 PBR × varian yang dipakai, MR_CarPaint × 4 finish, ContactShadow, SoftParticle, material glTFast hasil import Editor), dikumpulkan dalam satu SO di `Resources/` atau direferensikan scene bootstrap. Shader dan **varian** ikut build karena dipakai aset.
- Kalau tetap membuat material dari kode: `new Material(templateMaterialAsset)` (copy dari aset), bukan dari `Shader.Find`. Keyword sudah benar di template.
- **ShaderVariantCollection:** mainkan semua arena + showroom + garasi di Editor, lalu Project Settings > Graphics > *Save to asset* (`MR_Variants.shadervariants`), masukkan ke **Preloaded Shaders**. Keyword URP/Lit yang wajib ada di SVC/material: `_NORMALMAP`, `_METALLICSPECGLOSSMAP`, `_OCCLUSIONMAP`, `_DETAIL_MULX2` (kalau detail map dipakai), `_ALPHATEST_ON` (daun), `_SURFACE_TYPE_TRANSPARENT` (kaca), `_SPECULARHIGHLIGHTS_OFF` (opsional). Keyword global URP dari pipeline: `_MAIN_LIGHT_SHADOWS_CASCADE`, `_SHADOWS_SOFT` (Unity 6: juga `_SHADOWS_SOFT_LOW/_MEDIUM/_HIGH` sesuai tier), `FOG_LINEAR`/`FOG_EXP2` sesuai DayLookFix.
- **Always Included Shaders:** hanya untuk shader kecil buatan sendiri yang benar-benar dipanggil lewat nama (MR_ContactShadow, MR_SoftParticle). **Jangan** masukkan `Universal Render Pipeline/Lit` ke Always Included karena semua varian ikut ter-compile (build sangat lama + APK besar). Lebih baik lewat material aset + SVC.
- **URP stripping:** pastikan **semua** URP asset tier yang dipakai Android terdaftar di Quality Android. URP men-strip fitur yang tidak aktif di asset mana pun yang di-build, jadi kalau High tier dipakai di runtime, asset High harus ada di Quality Android. Graphics Settings: "Instancing Variants" = *Strip Unused* oke, kecuali ada GPU instancing runtime. "BatchRendererGroup Variants" = *Keep All* hanya kalau GPU Resident Drawer dipakai (di Android sebaiknya dimatikan).
- **Shader custom:** `#pragma target 3.5` (GLES 3.0) atau sediakan SubShader fallback. Hapus `only_renderers`/`exclude_renderers` yang membuang `gles3`. Shader Graph: Graph Settings > Precision = **Single** untuk shader yang menghitung posisi dunia/lighting (MR_CarPaint), half hanya untuk warna.
- **glTFast:** kalau import runtime tetap dipakai, sertakan shader/SVC glTFast untuk URP sesuai dokumentasi glTFast "Materials and Shader Variants" (nama persisnya cek di versi paket kalian). Kalau import di Editor, otomatis aman.

### #4 IL2CPP / native
- `Assets/link.xml`: preserve assembly glTFast (nama assembly sesuai versi, mis. `glTFast`, `Unity.Cloud.Draco`, `Unity.Cloud.Ktx`), plus assembly JSON yang dipakai. Untuk uji, Managed Stripping Level = **Minimal**.
- Target Architectures = **ARM64** saja (ARMv7 dimatikan). Pastikan `.so` decoder ada di `lib/arm64-v8a`.
- Burst: Project Settings > Burst AOT, target Android ARM64 aktif.
- **Build QC Linux dengan IL2CPP juga**, supaya backend-nya sama dengan Android.

### #5 Quality / URP per tier
- Project Settings > Quality: matriks **Android** dicentang untuk Low/Mid/High, default Android ditetapkan secara sadar. Tiap level menunjuk ke `MR_URP_Low/Mid/High.asset`.
- Setiap URP asset: Renderer List tidak kosong, Renderer Data: **Opaque Layer Mask = Everything** (atau minimal Default, Road, Props, Cars, Banner, Ground), Transparent Layer Mask sama. Rendering Path **Forward** untuk GLES (Forward+ dan Deferred jangan dulu di v0.3.x), **Depth Priming = Disabled**, MSAA 2× atau off. GPU Resident Drawer off.
- Kamera: Culling Mask = Everything kecuali layer UI-world. Renderer feature "Render Objects" diaudit filter layer-nya.

### #6 Presisi / NaN
- Precision Single untuk shader posisi/lighting. `max(x, 1e-4)` sebelum `pow`/`sqrt`/`normalize`. Normal map prosedural: importer tipe *Normal map* (atau unpack yang sesuai format).
- Debug: mode tampilan "NaN = magenta" di shader debug untuk uji di HP.

### #7 Bounds / #8 Index
- Setelah `SetVertices`: `mesh.RecalculateBounds()`. Shader yang menggeser vertex: perbesar `mesh.bounds`.
- Chunk jalan ≤ 60k vertex (mis. per 128 m), atau `mesh.indexFormat = IndexFormat.UInt32` (GLES3 mendukung). Tetap pilih chunk supaya culling efisien.

### #9 ASTC
- Player Settings > Android > Texture Compression Formats: **ASTC** utama, **ETC2** cadangan. Importer override Android per tipe seperti di #2. Jangan pakai `LoadRawTextureData` dengan format terkompresi di runtime tanpa cek `SupportsTextureFormat`.

### #10 glTFast ekstensi
- Cek tiap GLB: `gltf-transform inspect mobil.glb` (atau viewer glTF) dan lihat `extensionsUsed`. Kalau ada Draco/meshopt/WebP/basisu: pasang paket decoder yang sesuai, **atau** ekspor ulang tanpa ekstensi itu (mesh tak terkompresi + PNG/JPG). Opsi kedua lebih sederhana, dan ukuran tambahan 9 mobil masih wajar.
- Kredit CC-BY 9 model tetap dicantumkan di layar Kredit.

---

## 4. Gerbang QC Android (wajib lulus sebelum kirim)

**Prinsip:** llvmpipe Linux **tidak** mewakili HP. Lulus Linux hanya cek logika. Gerbang visual = **HP GLES nyata**.

### G0: Build sama
- [ ] Linux QC & Android dari **commit yang sama**, Build Profile setara (scene list, Graphics settings, SVC, stripping), **IL2CPP** keduanya.
- [ ] Nomor build + commit tampil kecil di HUD/menu.

### G1: Pemeriksaan statis build (otomatis, gagal = stop)
- [ ] Grep kode: 0 `Shader.Find` di luar allowlist, 0 `System.IO` ke `streamingAssetsPath`, 0 `"file://" +`, 0 `AsyncGPUReadback`/`ComputeShader` tanpa gerbang `SystemInfo`.
- [ ] Build report: setiap shader dalam daftar wajib (URP/Lit, Particles/Unlit, MR_CarPaint, MR_ContactShadow, MR_SoftParticle, shader material mobil) **ada** dengan varian `gles3` > 0. 0 baris `Shader error` / `GLSL` di Editor.log.
- [ ] Isi APK: semua file StreamingAssets/Addressables yang dirujuk ada, `.so` arm64 lengkap.
- [ ] PbrAudit editor: `[MR_PBR] flat=0` di 4 arena.

### G2: Boot di HP nyata (Development Build, Strict shader variant matching ON)
- [ ] `[MR_DIAG]` tercetak. `[MR_SHADER] found=1 supported=1` untuk semua nama.
- [ ] **Log wajib bersih** sepanjang sesi QC: 0 `Exception`, 0 `not supported`, 0 `variant ... not found`, 0 `GLSL`, 0 `[MR_LOAD] ok=0`, 0 `[MR_PBR] FLAT`.

### G3: Sensus scene di HP (ambang dari baseline Linux, per scene)
| Scene | Lulus bila |
|---|---|
| Showroom | `cars=1`, renderers mobil ≥ 90% baseline, `isVisible` mobil = true |
| Garasi | 9 mobil berhasil di-build satu per satu (`[MR_LOAD] CarGLB ok=1` ×9) |
| Pilih mobil | Preview `isVisible` = true untuk 9 mobil |
| Tiap arena (×4) | renderers ≥ 95% baseline Linux, `banner=1` & terlihat dari kamera start, `cars = 1 + jumlah AI`, colliders ≥ 95% baseline |

### G4: Screenshot otomatis di HP
- Pose kamera tetap: showroom, garasi ×9, pilih mobil, start line ×4 arena, tengah lap autoplay ×4, POV kokpit ×1. Total ≈ 20 gambar.
- Simpan ke `Application.persistentDataPath/qc/`, lalu `adb pull /sdcard/Android/data/<package>/files/qc/`.
- Cek otomatis per gambar: piksel hampir hitam (luma < 8) **< 25%**, piksel pink (255,0,255 ±20) **= 0**, varian luma > ambang (bukan gambar polos). Bandingkan dengan referensi Linux: SSIM ≥ 0.55. Longgar karena GPU berbeda, tapi cukup menangkap dunia kosong.
- Cek mata manusia 1 menit untuk semua gambar dalam satu lembar kontak.

### G5: Autoplay di HP
- [ ] 1 lap per arena dengan autoplay: finis, respawn ≤ 1, FPS min 1% ≥ 25 (Low) / 30 (Mid) / 45 (High).

### G6: Perangkat
- [ ] Minimal: **HP user (GLES)** + 1 HP Vulkan lain. Ideal: 1 Mali + 1 Adreno.
- [ ] Rilis hanya kalau G1–G5 hijau di semua perangkat minimal.

---

## 5. Urutan kerja yang disarankan (paling hemat)

1. **Langkah 0** di HP (tabrak barrier, cek minimap AI, catat GPU). 5 menit.
2. **Logcat satu sesi** dengan Development Build + Strict variant matching. 15 menit. Kemungkinan besar langsung menunjuk #1/#2/#3/#4.
3. Kalau log bersih: tambah `[MR_DIAG]`/`[MR_CENSUS]`/`[MR_PROBE]`, lalu **APK Vulkan-only** sebagai pembanding.
4. Perbaiki penyebab yang terbukti. **Sekaligus** lakukan perbaikan struktural yang memang sudah direncanakan untuk v0.3.1: GLB diimpor di Editor, PBR di-bake di Editor, material sebagai aset (tanpa `Shader.Find`), try/catch + fallback per tahap load.
5. Pasang gerbang G1–G5 di pipeline sebelum lanjut fitur v0.3.1.

## 6. Ketidakpastian
- Tanpa logcat, urutan #1–#4 bisa bertukar. #1 dan #2 paling cocok dengan pola "aset scene tampil, runtime hilang, jalan hitam, tidak pink".
- Penjelasan "kenapa Linux tampil" untuk #3A/B bergantung pada apakah build Linux QC benar-benar setara. Itu belum diketahui.
- Nama shader/SVC glTFast dan nama assembly untuk link.xml berbeda antarversi paket. Cek di versi yang terpasang.
- Bisa ada **lebih dari satu** penyebab sekaligus (mis. #1 untuk mobil + #2 untuk jalan hitam). Itu sebabnya log per tahap penting.

## 7. Yang perlu dikirim balik untuk diskusi berikutnya
1. `mr_v030.log` hasil Langkah 1 (atau potongan hasil grep).
2. Model HP + GPU + versi GLES.
3. Hasil uji tabrak barrier & titik AI di minimap.
4. Jawaban: Linux QC pakai Mono atau IL2CPP? GLB dimuat dari StreamingAssets atau diimpor di Editor? PBR di-bake di runtime atau Editor? Material dibuat dengan `Shader.Find`?
