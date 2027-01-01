// =============================================================================
//  Data Raja #1 Mr. Idin THE DRAGON, terkuat level dewa, terakhir diduel (15 -> 1).
//  Data: Resources/GerbangC/rivals.json.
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
        public int arena;           // index Bootstrap.ArenaNames, 4 = Cikampek-Purwakarta
        public int reqWins;
        public int reqBounty;
        public int rewardCoins;
        public string gaya;         // grip / hairpin / drift / topspeed / agresif / tanah / start / dewa
        public string dialog;       // kalimat face-off
        public string keahlian;     // teks skill raja di kartu Blacklist
        public int lvMesin, lvBan, lvRem, lvNitro, lvTurbo;   // tingkat upgrade mobil raja 0..3
        public float karetKejar, karetTunggu;   // rubber band maks
        public float tempo;         // seberapa penuh raja memakai mobilnya
        public int kmhSaran;        // kecepatan mobil pemain yang disarankan
        public int rasioMenang;     // % rasio menang pemain, tabel patch Blacklist persis
    }

    [Serializable]
    public class MRRivalsData
    {
        public MRRajaData[] rivals;
    }

    public enum MRStatusRaja { Terkunci, Terbuka, Terkalahkan }

    public static class MRRaja
    {
        public static MRRajaData RajaIdin { get; private set; }

        static int sesi;
        static int sesiSelesai;

        public static void MuatData()
        {
            var ta = Resources.Load<TextAsset>("GerbangC/rivals");
            if (ta == null) throw new InvalidOperationException("GerbangC/rivals.json tidak ada");
            var data = JsonUtility.FromJson<MRRivalsData>(ta.text);
            MRRajaData r = null;
            if (data != null && data.rivals != null)
                foreach (var x in data.rivals) if (x != null && x.rank == 1) r = x;
            if (r == null) throw new InvalidOperationException("rivals.json: Raja rank 1 tidak ada");
            if (Array.IndexOf(Bootstrap.CarModelKeys, r.carModel) < 0)
                throw new InvalidOperationException("rivals.json: carModel tidak dikenal: " + r.carModel);
            if (r.arena != Bootstrap.ArenaCikampek)
                throw new InvalidOperationException("rivals.json: arena Raja harus Cikampek (4): " + r.arena);
            if (r.reqWins < 0 || r.rewardCoins < 0 || string.IsNullOrEmpty(r.name))
                throw new InvalidOperationException("rivals.json: nilai Raja #1 tidak valid");
            if (Array.IndexOf(Bootstrap.CarModelKeys, r.carModel) != MRMobilRaja.MobilPerRank[0])
                throw new InvalidOperationException("rivals.json: mobil Raja #1 harus Dragon March");
            r.reqBounty = 0;   // bounty dibuang: tidak pernah jadi syarat
            RajaIdin = r;
        }

        public static bool SyaratTerpenuhi(out string alasan)
        {
            if (RajaIdin == null) MuatData();
            var d = GameSave.Data;
            // urutan duel 15 -> 1: Raja #1 hanya terbuka sesudah Raja #2 tumbang
            alasan = MRProgresKarier.Terkalahkan(2) ? "" : "Kalahkan Raja #2 dulu";
            if (d.wins < RajaIdin.reqWins)
                alasan += (alasan.Length > 0 ? "\n" : "") + $"Kurang {RajaIdin.reqWins - d.wins} kemenangan balap";
            return alasan.Length == 0;
        }

        public static MRStatusRaja Status()
        {
            if (MRProgresKarier.RajaIdinTerkalahkan) return MRStatusRaja.Terkalahkan;
            return SyaratTerpenuhi(out _) ? MRStatusRaja.Terbuka : MRStatusRaja.Terkunci;
        }

        public static int MulaiSesi() => ++sesi;

        // false = tidak ada yang diklaim (token basi/sudah dipakai, sudah pernah menang, atau save gagal)
        public static bool SelesaikanDuel(int token, bool menang, out int koin)
        {
            koin = 0;
            if (RajaIdin == null) MuatData();
            if (token != sesi || token == sesiSelesai) return false;
            if (!menang) { sesiSelesai = token; return true; }   // kalah: tanpa hadiah, boleh retry
            if (MRProgresKarier.RajaIdinTerkalahkan) return false;

            var d = GameSave.Data;
            int lama = d.coins;
            d.coins += RajaIdin.rewardCoins;
            // TandaiRajaIdinTerkalahkan menyimpan koin + tanda dalam SATU penulisan atomik
            if (!MRProgresKarier.TandaiRajaIdinTerkalahkan()) { d.coins = lama; return false; }
            sesiSelesai = token;
            koin = RajaIdin.rewardCoins;
            return true;
        }
    }
}
