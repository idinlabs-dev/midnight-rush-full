// Gerbang D (D8): data preset livery per Raja. Logika murni (diuji di tests/).
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRLiveryPreset
    {
        public int rank;
        public int livery;          // index Palette.LiveryNames
        public int stripe;          // 1 garis ganda, 2 sabuk samping, 3 atap two-tone
        public string warnaStripe;
    }

    [Serializable]
    public class MRLiveryDaftar { public MRLiveryPreset[] livery; }

    public static class MRLiveryData
    {
        static MRLiveryPreset[] semua;

        public static void MuatData()
        {
            var ta = Resources.Load<TextAsset>("GerbangD/livery-rival");
            var d = ta != null ? JsonUtility.FromJson<MRLiveryDaftar>(ta.text) : null;
            if (d == null || d.livery == null || d.livery.Length != 15)
                throw new InvalidOperationException("GerbangD/livery-rival.json harus berisi 15 preset");
            foreach (var p in d.livery)
                if (p == null || p.rank < 1 || p.rank > 15 || p.livery < 0 || p.livery > 3 || p.stripe < 1 || p.stripe > 3
                    || string.IsNullOrEmpty(p.warnaStripe))
                    throw new InvalidOperationException("livery-rival.json: preset tidak valid");
            semua = d.livery;
        }

        public static MRLiveryPreset Untuk(int rank)
        {
            if (semua == null) MuatData();
            foreach (var p in semua) if (p.rank == rank) return p;
            return null;
        }
    }
}
