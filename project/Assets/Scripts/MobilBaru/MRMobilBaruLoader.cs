// =============================================================================
//  Mobil Baru: pemilih model placeholder <-> GLB final Idin.
//  Konvensi file (tanpa ubah kode saat GLB datang):
//    Resources/MobilBaru/<id>.glb                  GLB final Idin (glTFast)
//    Resources/MobilBaru/<id>_albedo.png           tekstur PBR opsional
//    Resources/MobilBaru/<id>_normal.png
//    Resources/MobilBaru/<id>_metallic.png
//    Resources/MobilBaru/<id>_roughness.png
//    Resources/MobilBaru/<id>_livery.png           livery opsional
//  Selama GLB final belum ada, model lama placeholderModelKey yang tampil
//  dan log menandainya PLACEHOLDER dengan jelas.
//
//  SATU titik sambung di kode lama (dikerjakan SETELAH patch P11 masuk,
//  supaya tidak bentrok): di Car.cs CarRig.Build(), baris pemuatan prefab
//  ditambah fallback folder MobilBaru sebelum folder Models:
//    var prefab = modelKey != null
//        ? Resources.Load<GameObject>("MobilBaru/" + modelKey)
//          ?? Resources.Load<GameObject>("Models/" + modelKey)
//        : null;
//  Tanpa baris itu, GLB final di MobilBaru/ belum terbaca CarRig dan
//  placeholder tetap yang tampil (aman, tidak error).
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRMobilBaruLoader
    {
        public static bool GlbFinalAda(MRMobilBaruDef def)
            => def != null && Resources.Load<GameObject>("MobilBaru/" + def.id) != null;

        public static bool PlaceholderAda(MRMobilBaruDef def)
            => def != null && Resources.Load<GameObject>("Models/" + def.placeholderModelKey) != null;

        // Kunci model efektif untuk CarRig.Create(modelKey: ...).
        // GLB final ada -> id mobil baru. Belum ada -> placeholder lama.
        public static string ModelKeyEfektif(MRMobilBaruDef def)
        {
            if (def == null) return null;
            bool glbAda = GlbFinalAda(def);
            // Tanpa sambungan Car.cs, mengembalikan def.id akan membuat CarRig
            // mencari Models/<id>, gagal, lalu jatuh ke model dasar.
            if (glbAda && MRMobilBaruSambungan.CarRigTersambung) return def.id;
            Debug.Log("[MR_MOBILBARU] PLACEHOLDER " + def.nama +
                      " memakai model lama '" + def.placeholderModelKey + "' (" +
                      (glbAda ? "Car.cs belum disambung: jalankan menu Midnight Rush > Mobil Baru > Pasang Sambungan"
                              : "Resources/MobilBaru/" + def.id + ".glb belum ada") + ")");
            return def.placeholderModelKey;
        }

        // Buat rig visual mobil baru lewat jalur CarRig yang sudah ada
        // (roda berputar/belok, material PBR, livery, FX ikut semua).
        public static CarRig BuatRig(MRMobilBaruDef def, Color cat, int livery,
                                     bool isPlayer, bool hero = false)
        {
            return CarRig.Create("CarAI", cat, livery, isPlayer, hero,
                                 modelKey: ModelKeyEfektif(def));
        }

        public static CarRig BuatRigWarnaBawaan(MRMobilBaruDef def, int livery,
                                                bool isPlayer, bool hero = false)
        {
            int w = def != null ? Mathf.Clamp(def.warnaBawaan, 0, Palette.Paints.Length - 1) : 0;
            return BuatRig(def, Palette.Paints[w].col, livery, isPlayer, hero);
        }

        // Tekstur PBR lepas (opsional). Utamakan tekstur tertanam di GLB;
        // file lepas ini untuk livery/cat khusus. TODO integrasi setelah P11:
        // pasang ke material bernama "livery_sisi" (nama itu sengaja tidak
        // mengandung kata paint/body/bodi supaya tidak ditimpa CarMaterials;
        // material tak dikenal mempertahankan baseColorTexture-nya).
        public static Dictionary<string, Texture2D> MuatTeksturPbr(MRMobilBaruDef def)
        {
            var hasil = new Dictionary<string, Texture2D>();
            if (def == null) return hasil;
            foreach (var akhiran in new[] { "_albedo", "_normal", "_metallic", "_roughness", "_livery" })
            {
                var tex = Resources.Load<Texture2D>("MobilBaru/" + def.id + akhiran);
                if (tex != null) hasil[akhiran] = tex;
            }
            return hasil;
        }
    }
}
