# Midnight Rush v0.3.2 (Terang / Day Look) — Patch di atas v0.3.1

Basis: `source-v031-untuk-gemini.zip` (GLES3 only, FSR/MSAA/Native Render Pass OFF, showroom model asli dipertahankan).
Arah visual: **TERANG BIASA** (sesuai keputusan terbaru user; gaya neon gelap dibuang).

## Perubahan
1. **Stabilitas GLES3 & Anti Kotak Hitam (`ShadowTiers.cs`, `CarMaterials.cs`, `ShaderKeeper.cs`, `UniversalRenderPipelineGlobalSettings.asset`)**
   - `CarContactShadow` memakai `Sprites/Default` (fallback `URP/Unlit`) dengan alpha blend eksplisit & `_ALPHAPREMULTIPLY_ON` dimatikan agar tidak muncul kotak hitam pekat.
   - `CarMaterials.Paint()` dipaksa memakai `Universal Render Pipeline/Lit` di Android.
   - `ShadowTiers.Apply()` menurunkan `shadowStrength` ke `0.58f` agar bayangan lembut & detail bawah mobil/gedung tetap terbaca.
   - `ShaderKeeper.cs` menambah material penjaga `sprites_default`.
   - `UniversalRenderPipelineGlobalSettings.asset` mematikan `m_StripUnusedVariants`, `m_StripUnusedPostProcessingVariants`, dan `m_StripUnusedPostProcessingVariantsAndResources`.
2. **Angkat Kecerahan & Kontras Day Look (`ArenaDefs.cs`, `DayLookFix.cs`)**
   - `ArenaDefs.LightProfile` (terutama **Kota Senja** yang sebelumnya luma medium 28): matahari dinaikkan (`sunEuler.x 28 -> 38`, `sunIntensity 1.6 -> 2.15`), `skyExposure 1.25 -> 1.45`, ambient sky/equator/ground dinaikkan, kabut lebih tipis & jernih.
   - `DayLookFix.cs`: `exposure 0.22 -> 0.42`, `contrast 6 -> 10`, `saturation 4 -> 12`, `shadowStrength 0.85 -> 0.58`, `floorShowroom` & `roadCity` lebih terang bersih, fill light showroom dinaikkan (`0.35 -> 0.60`).
   - `DayHudTheme.cs` **tidak diubah** (tetap HUD netral oranye/charcoal/putih dari v0.3.1).
   - Showroom/garasi/pilih mobil model asli dari v0.3.1 **tidak diubah**.

## Langkah Tim
1. Timpa file di folder `project/` dari zip ini ke proyek v0.3.1.
2. Jalankan `ShaderKeeper.Run()` (atau `BuildSetup.SetupProject()`) sekali di Unity 6 sebelum build APK.
3. Build APK & tes di HP Android asli.
