// =============================================================================
//  Pengembangan 11 (H11): syarat buka part + hadiah part langka.
//  TAHAP PENGEMBANGAN (perintah Idin): semua syarat.terbuka=true di katalog.
//  Ubah ke false di JSON untuk mengaktifkan syarat menang/bounty/misi.
// =============================================================================
using System;

namespace MidnightRush
{
    public static class MRProgresPart
    {
        public const string PartHadiahRaja = "spoiler_03";

        public static bool Terbuka(MRPartModif p)
        {
            if (p == null || p.syarat == null) return false;
            var s = p.syarat;
            if (s.terbuka) return true;
            var d = GameSave.Data;
            return d.wins >= s.menangBalapan && d.bounty >= s.bounty && MisiSelesai(s.misiId);
        }

        static bool MisiSelesai(string id)
        {
            if (string.IsNullOrEmpty(id)) return true;
            var d = GameSave.Data;
            return (d.kontrakSulitSelesai != null && Array.IndexOf(d.kontrakSulitSelesai, id) >= 0)
                || (d.aktivitasSelesai != null && Array.IndexOf(d.aktivitasSelesai, id) >= 0);
        }

        public static string TeksSyarat(MRPartModif p)
        {
            if (p == null || p.syarat == null) return "";
            var s = p.syarat;
            if (s.terbuka) return s.langka ? "Langka - terbuka (pengembangan)" : "Terbuka (pengembangan)";
            var d = GameSave.Data;
            string t = "";
            if (s.menangBalapan > 0) t += $"Menang {s.menangBalapan} balapan ({Math.Min(d.wins, s.menangBalapan)}/{s.menangBalapan}). ";
            if (s.bounty > 0) t += $"Bounty {s.bounty:N0} ({Math.Min(d.bounty, s.bounty):N0}). ";
            if (!string.IsNullOrEmpty(s.misiId)) t += $"Selesaikan {s.misiId}{(MisiSelesai(s.misiId) ? " (sudah)" : "")}. ";
            return t.Length > 0 ? t.Trim() : "Belum terbuka";
        }

        // Hadiah khusus: masuk inventaris SEKALI (kepemilikan = tanda sudah diklaim).
        public static bool BeriHadiahPart(string idPart, out string pesan)
        {
            var p = MRKatalogPart.Cari(idPart);
            if (p == null) { pesan = "Part hadiah tidak dikenal."; return false; }
            if (MRGarasiPribadi.Dimiliki(idPart)) { pesan = "Hadiah sudah pernah diterima."; return false; }
            var d = GameSave.Data;
            var lama = d.inventarisSparepart;
            d.inventarisSparepart = MRGarasiPribadi.Tambah(lama, idPart);
            if (!GameSave.Store()) { d.inventarisSparepart = lama; pesan = "Gagal menyimpan hadiah."; return false; }
            pesan = "HADIAH: " + p.nama + " masuk garasi pribadi!";
            return true;
        }
    }
}
