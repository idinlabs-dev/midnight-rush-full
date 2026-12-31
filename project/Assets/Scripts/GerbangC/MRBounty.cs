// =============================================================================
//  Gerbang C (C4): bounty sesi -> bounty karier (roadmap §6, §9.2, §12).
//
//  ATURAN KERAS roadmap:
//   - Bounty = skor progres, TIDAK bisa dibelanjakan. Koin = uang belanja.
//   - Hadiah koin kejaran terpisah, bukan menukar/mengurangi bounty.
//   - Bounty sesi baru sah masuk total karier setelah LOLOS.
//   - Tertangkap: bounty sesi hangus + denda terbatas; progres karier utuh.
//   - Anti klaim ganda: token sesi. Satu kontrak = paling banyak satu hasil.
//
//  Angka dari Resources/GerbangC/bounty.json (sementara, tuning dari tes HP).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRBountyData
    {
        public int bountyPerDetikDikejar = 25;
        public int bountyMilestoneDetik = 30;      // tiap kelipatan durasi ini
        public int bountyPerMilestone = 400;
        public int bountyLolos = 1000;             // bonus berhasil lolos
        public int koinHadiahLolos = 1200;         // terpisah dari bounty
        public int dendaTertangkapMaks = 800;      // terbatas, tidak bikin soft-lock
    }

    public struct MRHasilKejaran
    {
        public bool lolos;
        public int bountySesi;        // yang sah masuk karier (0 bila tertangkap)
        public int koinHadiah;        // terpisah
        public int denda;             // 0 bila lolos
    }

    public static class MRBounty
    {
        public static MRBountyData Data { get; private set; }

        static int sesi;
        static int sesiSelesai;

        public static void MuatData()
        {
            var ta = Resources.Load<TextAsset>("GerbangC/bounty");
            if (ta == null) throw new InvalidOperationException("GerbangC/bounty.json tidak ada");
            var d = JsonUtility.FromJson<MRBountyData>(ta.text);
            if (d == null || d.bountyPerDetikDikejar < 0 || d.bountyMilestoneDetik <= 0 || d.bountyPerMilestone < 0
                || d.bountyLolos < 0 || d.koinHadiahLolos < 0 || d.dendaTertangkapMaks < 0)
                throw new InvalidOperationException("GerbangC/bounty.json tidak valid");
            Data = d;
        }

        // per detik penuh + milestone; bonus lolos ditambahkan saat Selesaikan
        public static int HitungBountySesi(float durasiDikejar)
        {
            if (Data == null) MuatData();
            int detik = Mathf.FloorToInt(Mathf.Clamp(durasiDikejar, 0f, 3600f));
            return detik * Data.bountyPerDetikDikejar + detik / Data.bountyMilestoneDetik * Data.bountyPerMilestone;
        }

        public static int MulaiSesi() => ++sesi;

        // false = token basi/sudah dipakai, atau save gagal (perubahan dibatalkan, boleh dicoba lagi)
        public static bool Selesaikan(int token, bool lolos, float durasiDikejar, out MRHasilKejaran hasil,
                                      float pengaliHeat = 1f, int bonusSesi = 0)
        {
            if (Data == null) MuatData();
            hasil = new MRHasilKejaran { lolos = lolos };
            if (token != sesi || token == sesiSelesai) return false;

            var d = GameSave.Data;
            int koinLama = d.coins, bountyLama = d.bounty;
            if (lolos)
            {
                hasil.bountySesi = Mathf.RoundToInt((HitungBountySesi(durasiDikejar) + Data.bountyLolos) * pengaliHeat) + bonusSesi;
                hasil.koinHadiah = Data.koinHadiahLolos;
                d.bounty += hasil.bountySesi;
                d.coins += hasil.koinHadiah;
            }
            else
            {
                hasil.denda = Mathf.Min(Data.dendaTertangkapMaks, Mathf.Max(0, d.coins));
                d.coins -= hasil.denda;
            }

            if (!GameSave.Store())
            {
                d.coins = koinLama;
                d.bounty = bountyLama;
                return false;
            }
            sesiSelesai = token;
            return true;
        }
    }
}
