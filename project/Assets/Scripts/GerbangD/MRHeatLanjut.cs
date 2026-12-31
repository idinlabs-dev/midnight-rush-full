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
            Heat2 = Muat("GerbangD/heat2", 2);
            Heat3 = Muat("GerbangD/heat3", 3);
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

        // null = Heat 1 (perilaku Gerbang C)
        public static MRHeatLanjutData Untuk(int heat) =>
            heat >= 3 ? Heat3 : heat == 2 ? Heat2 : null;
    }

    // eskalasi selama satu kontrak
    public class MRHeatEskalasi
    {
        public int Heat { get; private set; } = 1;
        public int HeatMaks { get; private set; } = 1;
        public float DurasiDiHeat { get; private set; }
        float detikNaikDariHeat1 = 25f;

        public void Mulai(int heatMaks, float detikNaikHeat2)
        {
            HeatMaks = Mathf.Clamp(heatMaks, 1, 3);
            Heat = HeatMaks >= 3 ? 2 : 1;
            detikNaikDariHeat1 = detikNaikHeat2;
            DurasiDiHeat = 0f;
        }

        // P9: paksa heat awal minimum (kontrak sulit / heat tersimpan)
        public void Minimal(int heat)
        {
            heat = Mathf.Clamp(heat, 1, 3);
            HeatMaks = Mathf.Max(HeatMaks, heat);
            if (heat > Heat) { Heat = heat; DurasiDiHeat = 0f; }
        }

        // true tepat saat heat naik; waktu hanya berjalan saat DIKEJAR
        public bool Tick(float dt, bool dikejar)
        {
            if (!dikejar) return false;
            DurasiDiHeat += dt;
            if (Heat >= HeatMaks) return false;
            float batas = Heat == 1 ? detikNaikDariHeat1 : MRHeatLanjut.Heat2.detikNaikHeat;
            if (DurasiDiHeat < batas) return false;
            Heat++;
            DurasiDiHeat = 0f;
            return true;
        }

        public float PengaliBounty => Heat == 1 ? 1f : MRHeatLanjut.Untuk(Heat).pengaliBounty;
    }
}
