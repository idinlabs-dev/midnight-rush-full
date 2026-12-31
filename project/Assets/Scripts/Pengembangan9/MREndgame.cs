// =============================================================================
//  Pengembangan 9 (F1+F3): endgame setelah Raja #1 — rematch dan kontrak sulit.
//  Satu sesi = satu klaim (token). Gagal menyimpan = perubahan dibatalkan.
//  Data: Resources/Pengembangan9/endgame.json (angka sementara, tuning HP).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRKontrakSulitData
    {
        public string id; public string nama;
        public int heat; public float targetDetik; public int roadblock;
        public int HeatMulai => roadblock > 0 ? 3 : Mathf.Clamp(heat, 1, 3);   // roadblock hanya ada di Heat 3
        public float Target => targetDetik > 0f ? targetDetik : 60f;
    }

    [Serializable]
    public class MREndgameData
    {
        public float pengaliSkillRematchPerMenang = 0.01f;
        public float pengaliSkillRematchMaks = 1.10f;
        public float rasioHadiahRematchAwal = 0.5f;
        public float rasioHadiahRematchLantai = 0.15f;
        public int hadiahKontrakSulitKoin = 4000;
        public int hadiahKontrakSulitBounty = 2500;
        public float rasioUlangKontrakSulit = 0.3f;
        public MRKontrakSulitData[] kontrakSulit;
    }

    public class MRHasilKontrakSulit
    {
        public bool berhasil, pertama;
        public int koin, bounty;
        public string alasan = "";
    }

    public static class MREndgame
    {
        static MREndgameData data;
        public static MREndgameData Data => data ?? (data = Muat());
        public static MREndgameData Muat()
        {
            data = MRP9Data.Muat<MREndgameData>("endgame");
            data.kontrakSulit = data.kontrakSulit ?? new MRKontrakSulitData[0];
            return data;
        }

        public static bool RematchTerbuka(int rank) =>
            rank >= 1 && rank <= MRRajaPenuh.Jumlah && MRProgresKarier.Terkalahkan(rank);
        public static bool EndgameTerbuka() => MRProgresKarier.Terkalahkan(1);
        public static int Menang(int rank) =>
            rank >= 1 && rank <= MRRajaPenuh.Jumlah ? GameSave.Data.rematchMenang[rank - 1] : 0;

        public static float SkillRematch(MREndgameData d, int rank, int menangRematch)
        {
            float naik = 1f + Mathf.Max(0, menangRematch) * d.pengaliSkillRematchPerMenang;
            return MRRajaPenuh.SkillAI(rank) * Mathf.Min(naik, d.pengaliSkillRematchMaks);
        }

        public static int HadiahRematch(MREndgameData d, int rank, int menangRematch)
        {
            var r = MRRajaPenuh.Untuk(rank);
            if (r == null) return 0;
            float rasio = Mathf.Max(d.rasioHadiahRematchLantai,
                d.rasioHadiahRematchAwal / (1f + Mathf.Max(0, menangRematch)));
            return Mathf.RoundToInt(r.rewardCoins * rasio);
        }

        // ---------------- klaim rematch ----------------
        static int sesiRematch, rematchSelesai, rankRematch;

        // 0 = ditolak (Raja belum terkalahkan)
        public static int MulaiRematch(int rank)
        {
            if (!RematchTerbuka(rank)) return 0;
            rankRematch = rank;
            return ++sesiRematch;
        }

        public static bool SelesaikanRematch(int token, bool menang, out int koin)
        {
            koin = 0;
            if (token == 0 || token != sesiRematch || token == rematchSelesai) return false;
            if (!menang) { rematchSelesai = token; return true; }
            var s = GameSave.Data;
            int i = rankRematch - 1;
            int hadiah = HadiahRematch(Data, rankRematch, s.rematchMenang[i]);
            int lama = s.rematchMenang[i];
            s.coins += hadiah; s.wins++; s.rematchMenang[i] = Mathf.Min(999, lama + 1);
            if (!GameSave.Store()) { s.coins -= hadiah; s.wins--; s.rematchMenang[i] = lama; return false; }
            rematchSelesai = token;
            koin = hadiah;
            return true;
        }

        // ---------------- kontrak sulit ----------------
        static int sesiSulit, sulitSelesai;
        static MRKontrakSulitData sulit;

        public static int MulaiKontrakSulit(MRKontrakSulitData k)
        {
            if (k == null || !EndgameTerbuka()) return 0;
            sulit = k;
            return ++sesiSulit;
        }

        public static string Syarat(MRKontrakSulitData k) =>
            $"Heat {k.HeatMulai} • dikejar {k.Target:0} dtk lalu lolos" +
            (k.roadblock > 0 ? $" • lewati {k.roadblock} roadblock" : "");

        // false = token basi/terpakai atau gagal menyimpan (boleh diulang bila gagal simpan)
        public static bool SelesaikanKontrakSulit(int token, bool lolos, float durasi, int roadblockLewat, out MRHasilKontrakSulit h)
        {
            h = new MRHasilKontrakSulit();
            if (token == 0 || token != sesiSulit || token == sulitSelesai) return false;
            if (!lolos) h.alasan = "Tertangkap";
            else if (durasi < sulit.Target) h.alasan = $"Durasi kurang {sulit.Target - durasi:0} dtk";
            else if (roadblockLewat < sulit.roadblock) h.alasan = $"Roadblock kurang {sulit.roadblock - roadblockLewat}";
            if (h.alasan.Length > 0) { sulitSelesai = token; return true; }

            var s = GameSave.Data;
            bool pertama = Array.IndexOf(s.kontrakSulitSelesai, sulit.id) < 0;
            float rasio = pertama ? 1f : Mathf.Clamp01(Data.rasioUlangKontrakSulit);
            int koin = Mathf.RoundToInt(Data.hadiahKontrakSulitKoin * rasio);
            int bounty = Mathf.RoundToInt(Data.hadiahKontrakSulitBounty * rasio);
            var lama = s.kontrakSulitSelesai;
            s.coins += koin; s.bounty += bounty;
            if (pertama) s.kontrakSulitSelesai = MRSaveV4.Tambah(lama, sulit.id);
            if (!GameSave.Store()) { s.coins -= koin; s.bounty -= bounty; s.kontrakSulitSelesai = lama; return false; }
            sulitSelesai = token;
            h.berhasil = true; h.pertama = pertama; h.koin = koin; h.bounty = bounty;
            return true;
        }
    }
}
