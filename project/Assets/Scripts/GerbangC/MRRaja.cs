// =============================================================================
//  Gerbang C (C5): data Raja + syarat + hadiah duel Raja #15 (roadmap §8).
//  Data: Resources/GerbangC/rivals.json. Gerbang C HANYA Raja #15.
//
//  Alur duel (BootstrapGerbangC.MulaiDuelRaja) memakai StartRace() yang sama:
//  1 lawan, cutscene face-off MRCutscene, countdown normal.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRRajaData
    {
        public int rank;
        public string name;
        public string alias;
        public string carModel;     // kunci Bootstrap.CarModelKeys, mis. "stuttgart_s"
        public string colorHex;
        public int arena;           // index Bootstrap.ArenaNames, 0 = Kota Neon
        public int reqWins;
        public int reqBounty;
        public int rewardCoins;
        public string gaya;         // Gerbang D: grip / drift / topspeed / agresif
        public string dialog;       // Gerbang D: kalimat face-off
    }

    [Serializable]
    public class MRRivalsData
    {
        public MRRajaData[] rivals;
    }

    public enum MRStatusRaja { Terkunci, Terbuka, Terkalahkan }

    public static class MRRaja
    {
        public static MRRajaData Raja15 { get; private set; }

        static int sesi;
        static int sesiSelesai;

        public static void MuatData()
        {
            var ta = Resources.Load<TextAsset>("GerbangC/rivals");
            if (ta == null) throw new InvalidOperationException("GerbangC/rivals.json tidak ada");
            var data = JsonUtility.FromJson<MRRivalsData>(ta.text);
            MRRajaData r = null;
            if (data != null && data.rivals != null)
                foreach (var x in data.rivals) if (x != null && x.rank == 15) r = x;
            if (r == null) throw new InvalidOperationException("rivals.json: Raja rank 15 tidak ada");
            if (Array.IndexOf(Bootstrap.CarModelKeys, r.carModel) < 0)
                throw new InvalidOperationException("rivals.json: carModel tidak dikenal: " + r.carModel);
            if (r.arena < 0 || r.arena >= Bootstrap.ArenaNames.Length)
                throw new InvalidOperationException("rivals.json: arena di luar 0..4: " + r.arena);
            if (r.reqWins < 0 || r.reqBounty < 0 || r.rewardCoins < 0 || string.IsNullOrEmpty(r.name))
                throw new InvalidOperationException("rivals.json: nilai Raja #15 tidak valid");
            Raja15 = r;
        }

        public static bool SyaratTerpenuhi(out string alasan)
        {
            if (Raja15 == null) MuatData();
            var d = GameSave.Data;
            bool menang = d.wins >= Raja15.reqWins, bounty = d.bounty >= Raja15.reqBounty;
            string a = menang ? "" : $"Kurang {Raja15.reqWins - d.wins} kemenangan balap";
            string b = bounty ? "" : $"Kurang {Raja15.reqBounty - d.bounty:N0} bounty dari kontrak kejaran";
            alasan = a.Length > 0 && b.Length > 0 ? a + "\n" + b : a + b;
            return menang && bounty;
        }

        public static MRStatusRaja Status()
        {
            if (MRProgresKarier.Raja15Terkalahkan) return MRStatusRaja.Terkalahkan;
            return SyaratTerpenuhi(out _) ? MRStatusRaja.Terbuka : MRStatusRaja.Terkunci;
        }

        public static int MulaiSesi() => ++sesi;

        // false = tidak ada yang diklaim (token basi/sudah dipakai, sudah pernah menang, atau save gagal)
        public static bool SelesaikanDuel(int token, bool menang, out int koin)
        {
            koin = 0;
            if (Raja15 == null) MuatData();
            if (token != sesi || token == sesiSelesai) return false;
            if (!menang) { sesiSelesai = token; return true; }   // kalah: tanpa hadiah, boleh retry
            if (MRProgresKarier.Raja15Terkalahkan) return false;

            var d = GameSave.Data;
            int lama = d.coins;
            d.coins += Raja15.rewardCoins;
            // TandaiRaja15Terkalahkan menyimpan koin + tanda dalam SATU penulisan atomik
            if (!MRProgresKarier.TandaiRaja15Terkalahkan()) { d.coins = lama; return false; }
            sesiSelesai = token;
            koin = Raja15.rewardCoins;
            return true;
        }
    }
}
