// =============================================================================
//  Mobil Sport: pemilih model placeholder <-> GLB final.
//  Konvensi file (tanpa ubah kode saat GLB datang):
//    Resources/MobilSport/<id>.glb                  GLB final (glTFast)
//    Resources/MobilSport/<id>_albedo.png           tekstur PBR opsional
//    Resources/MobilSport/<id>_normal.png
//    Resources/MobilSport/<id>_metallic.png
//    Resources/MobilSport/<id>_roughness.png
//    Resources/MobilSport/<id>_livery.png           livery opsional
//  Selama GLB final belum ada, model lama placeholderModelKey yang tampil
//  dan log menandainya PLACEHOLDER dengan jelas.
//
//  Car.cs SUDAH disambung: MobilSport/ -> MobilBaru/ -> Models/.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRMobilSportLoader
    {
        public static bool GlbFinalAda(MRMobilSportDef def)
            => def != null && Resources.Load<GameObject>("MobilSport/" + def.id) != null;

        public static bool PlaceholderAda(MRMobilSportDef def)
            => def != null && Resources.Load<GameObject>("Models/" + def.placeholderModelKey) != null;

        // Kunci model efektif untuk CarRig.Create(modelKey: ...).
        // GLB final ada -> id mobil sport. Belum ada -> placeholder lama.
        public static string ModelKeyEfektif(MRMobilSportDef def)
        {
            if (def == null) return null;
            if (GlbFinalAda(def)) return def.id;
            Debug.Log("[MR_MOBILSPORT] PLACEHOLDER " + def.nama +
                      " memakai model lama '" + def.placeholderModelKey +
                      "' (GLB final Resources/MobilSport/" + def.id + ".glb belum ada)");
            return def.placeholderModelKey;
        }

        // Buat rig visual mobil sport lewat jalur CarRig yang sudah ada
        // (roda berputar/belok, material PBR, livery, FX ikut semua).
        public static CarRig BuatRig(MRMobilSportDef def, Color cat, int livery,
                                     bool isPlayer, bool hero = false)
        {
            return CarRig.Create("CarAI", cat, livery, isPlayer, hero,
                                 modelKey: ModelKeyEfektif(def));
        }

        public static CarRig BuatRigWarnaBawaan(MRMobilSportDef def, int livery,
                                                bool isPlayer, bool hero = false)
        {
            int w = def != null ? Mathf.Clamp(def.warnaBawaan, 0, Palette.Paints.Length - 1) : 0;
            return BuatRig(def, Palette.Paints[w].col, livery, isPlayer, hero);
        }

        // Tekstur PBR lepas (opsional). Utamakan tekstur tertanam di GLB;
        // file lepas ini untuk livery/cat khusus. TODO integrasi saat integrasi gelombang:
        // pasang ke material bernama "livery_sisi" (nama itu sengaja tidak
        // mengandung kata paint/body/bodi supaya tidak ditimpa CarMaterials;
        // material tak dikenal mempertahankan baseColorTexture-nya).
        public static Dictionary<string, Texture2D> MuatTeksturPbr(MRMobilSportDef def)
        {
            var hasil = new Dictionary<string, Texture2D>();
            if (def == null) return hasil;
            foreach (var akhiran in new[] { "_albedo", "_normal", "_metallic", "_roughness", "_livery" })
            {
                var tex = Resources.Load<Texture2D>("MobilSport/" + def.id + akhiran);
                if (tex != null) hasil[akhiran] = tex;
            }
            return hasil;
        }
    }
}
