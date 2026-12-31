// =============================================================================
//  Pengembangan 10 (G6): audit rilis dari catatan patch — daftar periksa,
//  bukan gameplay. Status di Resources/Pengembangan10/audit-rilis.json;
//  pemeriksaan otomatis di Editor: Assets/Editor/MRAuditBuild.cs.
// =============================================================================
using System;
using System.Text;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRButirAudit { public string id, status, catatan; }

    [Serializable]
    public class MRDaftarAudit { public MRButirAudit[] butir = new MRButirAudit[0]; }

    public static class MRAuditRilis
    {
        // status: beres | cek_hp | belum | keputusan_idin
        public const string Beres = "beres", CekHp = "cek_hp", Belum = "belum", KeputusanIdin = "keputusan_idin";
        public static readonly string[] Wajib =
        {
            "papan_toko_mirip_merek", "atribusi_cc_by", "kredit_osm_odbl",
            "shader_tidak_terstrip", "ikon_splash_final", "keputusan_play_store_terpisah"
        };

        public static int VersiSave => MRSaveStore.Versi;

        public static MRDaftarAudit Muat()
        {
            var ta = Resources.Load<TextAsset>("Pengembangan10/audit-rilis");
            try { if (ta != null) return JsonUtility.FromJson<MRDaftarAudit>(ta.text) ?? new MRDaftarAudit(); }
            catch (Exception e) { Debug.LogWarning("[MR_P10] audit-rilis.json rusak: " + e.Message); }
            return new MRDaftarAudit();
        }

        public static string Status(MRDaftarAudit d, string id)
        {
            foreach (var b in d.butir) if (b != null && b.id == id) return b.status;
            return Belum;     // butir hilang dianggap belum
        }

        public static bool SiapRilis(MRDaftarAudit d)
        {
            foreach (var id in Wajib) if (Status(d, id) != Beres) return false;
            return true;
        }

        public static string Laporan(MRDaftarAudit d)
        {
            var s = new StringBuilder();
            foreach (var id in Wajib) s.Append(id).Append(": ").Append(Status(d, id)).Append('\n');
            return s.Append(SiapRilis(d) ? "SIAP RILIS" : "BELUM SIAP RILIS").ToString();
        }
    }
}
