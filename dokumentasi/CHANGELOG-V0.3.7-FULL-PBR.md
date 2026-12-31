# Midnight Rush v0.3.7 — Wajib Full PBR 512² di Semua Objek 3D

Basis: `source-v031-untuk-gemini.zip` + seluruh perbaikan `v0.3.6` (UE5-style multi-octave PBR `512²`), `v0.3.5` (fix arah mobil kebalik 180°, aspal Kota Cerah, stat dinamis Pilih Mobil, ContactShadow, HUD), `v0.3.4` (Genshin HD & Ramah RAM), dan `v0.3.3` (Anti-Ghosting GLES3).

## Update v0.3.7
- **`PbrLibrary.cs`**: pengecualian `showroom`, `cockpit`, `driver`, `car_*` **dihapus**. Semua objek 3D sekarang wajib memakai tekstur PBR `512²` (Albedo + Normal + Metallic/Roughness + baked Cavity AO) kecuali elemen non-3D/gambar (`UI`, `banner`, `billboard`, `poster`, `contactshadow`, `sky`, `marka`, lampu/emisi, dan `gauge`/`mirror`).
- **Pemetaan material tambahan:** `floor/lantai/stage`, `paint/catmetalik/body`, `steer/dash/interior`, `sleeve/glove/hand`.
- **`Game.cs`**: `PbrLibrary.ApplyToScene()` juga langsung dipanggil saat `BuildShowroom()` selesai supaya showroom, mobil preview, dan interior langsung bertekstur sejak Menu Utama / Garasi / Pilih Mobil.
