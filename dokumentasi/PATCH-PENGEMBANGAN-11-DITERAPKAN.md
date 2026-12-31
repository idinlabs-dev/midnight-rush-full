# Patch Pengembangan 11 Diterapkan — TIDAK Dibuild

Tanggal: 31 Des 2026 dini hari WIB. Perintah Idin: "masukin ke patch jangan
build dulu biar nanti sekalian sama assets mobil".

## Patch
- `midnight-rush-pengembangan-11-FIX_0_n0x0.zip` — 519.758 byte, 257 file
  (287 entri termasuk folder).
- H0–H12 modifikasi mendalam + garasi pribadi, 338 tes lulus menurut Idin.
- Laporan Idin dibaca: `docs/LAPORAN-PATCH-PENGEMBANGAN-11.md` +
  `DAFTAR-PERUBAHAN.txt`. Cara pasang: salin `project/` menimpa, jangan hapus
  Models/tekstur/audio. Tidak ada daftar file yang harus dihapus.

## Pemasangan ke project (v0.9.0 code 33)
Patch berisi source lengkap basis P10, jadi pemasangan selektif supaya hook
audio + unlock v0.9.0 tidak tertimpa basis lama:

- **20 file baru** dipasang: `Scripts/Pengembangan11/` 15 .cs +
  `Resources/Pengembangan11/` 5 JSON katalog/preset.
- **9 file berubah** dari daftar Idin dipasang langsung (project masih sama
  dengan basis P10): Car.cs, CarMaterials.cs, CarPhysics.cs,
  Day2/CarThumbnails.cs, GerbangC/BootstrapGerbangC.cs,
  GerbangE/BootstrapGerbangEDamage.cs, GerbangE/BootstrapGerbangEModif.cs,
  Pengembangan10/MREditorStiker.cs, Pengembangan10/MRStikerRig.cs.
- **3 file merge 3-arah** (basis P10 → patch P11 + edit project), bersih
  tanpa konflik: Game.cs (hook audio 21 titik utuh),
  GerbangB/BootstrapGerbangB.cs (hook 1 utuh), GerbangB/MRSaveV2.cs
  (unlock semua mobil + pembukaSelesai utuh).
- **4 file project dipertahankan** (patch = basis lama, project berisi
  unlock/hook): rivals.json + rivals-penuh.json (syarat Raja 0),
  GerbangB/MRJelajah.cs (hook nitro), GerbangD/MRKarierLanjut.cs
  (HeatTerbuka 3).
- 180 file patch identik dengan project, tidak disentuh.
- Patch tidak berisi `UniversalRenderPipelineGlobalSettings.asset`;
  stripping project tetap `m_StripUnusedVariants: 1`.
- `ArenaCikampek/` (186 file) + `MRReal/` (91 file) utuh, tidak ada aset
  berat di patch.
- Backup sebelum pasang: `backup-sebelum-pengembangan11/scripts-v0.9.0.tar.gz`.
- Source mobil baru placeholder (terpisah) TIDAK diterapkan, tidak disentuh.

## Unlock (diperiksa, tidak ada yang perlu dibetulkan)
- Katalog P11: 46 part semua `syarat.terbuka: true` (velg-ban 8, bodykit 13,
  detail 9, upgrade 16), struktur syarat menang/bounty/misi/langka tetap ada.
- `stiker.json` presetPartVonisHp: true; `ekonomi-mobil.json` 9 mobil
  terbukaAwal: true; MRSaveV2 unlock mobil + Blacklist utuh hasil merge;
  syarat Raja 0 + Heat 3 dipertahankan dari project.

## Audio
- 36 file audio utuh, `MRAudioPack.cs` tidak ditimpa.
- Hook: Game.cs 21 titik, BootstrapGerbangB 1, MRJelajah 1 — semua utuh
  hasil merge/pertahankan. Hook kejaran polisi tidak berubah.

## Verifikasi
- Tidak ada kelas ganda baru dari P11 (Bootstrap partial memang pola lama;
  nama ganda lama MeshBuilder/MatDef/dll adalah tipe bersarang pra-v0.9.0).
- Versi tetap **0.9.0 code 33**. Unity TIDAK dijalankan, APK TIDAK dibuat.

## Status
Siap build sekalian assets mobil buatan Idin, menunggu perintah gas.
Catatan Idin: posisi velg/body kit/knalpot/stiker 3D belum dikalibrasi pada
model asli; angka balancing sementara; belum dites HP.
