// Gerbang D (D1): Heat 2-3. Yang naik: jumlah unit wajar, koordinasi, agresivitas
// dan pengali bounty - bukan kecepatan curang (roadmap §9.1). Logika murni.
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRHeatLanjutData
    {
        public int heat = 2;
        public int unitMin = 2, unitMaks = 3;
        public float pengaliKecepatanPolisi = 1.0f;
        public float agresivitas = 0.5f;        // 0..1, peluang side-swipe
        public float jedaManuverDetik = 4f;     // cooldown antar manuver
        public bool roadblock = false;          // Heat 3 saja
        public float detikNaikHeat = 30f;       // dikejar di heat ini selama ini -> naik
        public float pengaliBounty = 1.5f;
    }

    public static class MRHeatLanjut
    {
        public static MRHeatLanjutData Heat2 { get; private set; }
        public static MRHeatLanjutData Heat3 { get; private set; }

        public static void MuatData()
        {
            Heat2 = null; Heat3 = null;   // Heat dibuang total
        }

        static MRHeatLanjutData Muat(string path, int heat)
        {
            var ta = Resources.Load<TextAsset>(path);
            if (ta == null) throw new InvalidOperationException(path + ".json tidak ada");
            var d = JsonUtility.FromJson<MRHeatLanjutData>(ta.text);
            if (d == null || d.heat != heat) throw new InvalidOperationException(path + ": heat tidak cocok");
            if (d.unitMin < 1 || d.unitMaks < d.unitMin || d.unitMaks > 4 || d.agresivitas < 0f || d.agresivitas > 1f
                || d.jedaManuverDetik <= 0f || d.pengaliBounty < 1f || d.pengaliKecepatanPolisi > 1.1f)
                throw new InvalidOperationException(path + ": nilai tidak valid");
            return d;
        }

        public static MRHeatLanjutData Untuk(int heat) => null;   // Heat dibuang
    }

    // eskalasi selama satu kontrak
    public class MRHeatEskalasi
    {
        public int Heat { get; private set; } = 0;
        public int HeatMaks { get; private set; } = 0;
        public float DurasiDiHeat { get; private set; }
        float detikNaikDariHeat1 = 25f;

        public void Mulai(int heatMaks, float detikNaikHeat2)
        {
            HeatMaks = 0; Heat = 0; DurasiDiHeat = 0f;   // Heat dibuang
        }

        // P9: paksa heat awal minimum (kontrak sulit / heat tersimpan)
        public void Minimal(int heat) { Heat = 0; HeatMaks = 0; }   // Heat dibuang

        // Heat dibuang: tidak pernah naik.
        public bool Tick(float dt, bool dikejar) => false;

        public float PengaliBounty => 1f;   // bounty dibuang
    }
}
