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
        // Sistem bounty dibuang total: semua angka 0, tidak ada yang diberikan/diambil.
        public int bountyPerDetikDikejar = 0;
        public int bountyMilestoneDetik = 30;
        public int bountyPerMilestone = 0;
        public int bountyLolos = 0;
        public int koinHadiahLolos = 0;
        public int dendaTertangkapMaks = 0;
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
            // paksa nol walau JSON lama masih berisi angka bounty
            d.bountyPerDetikDikejar = 0; d.bountyPerMilestone = 0; d.bountyLolos = 0;
            d.koinHadiahLolos = 0; d.dendaTertangkapMaks = 0;
            Data = d;
        }

        // per detik penuh + milestone; bonus lolos ditambahkan saat Selesaikan
        public static int HitungBountySesi(float durasiDikejar) => 0;   // bounty dibuang

        public static int MulaiSesi() => ++sesi;

        // Bounty dibuang: tidak memberi/mengambil bounty maupun koin, tidak ada denda.
        public static bool Selesaikan(int token, bool lolos, float durasiDikejar, out MRHasilKejaran hasil,
                                      float pengaliHeat = 1f, int bonusSesi = 0)
        {
            hasil = new MRHasilKejaran { lolos = lolos };
            if (token != sesi || token == sesiSelesai) return false;
            sesiSelesai = token;
            return true;
        }
    }
}
