// Gerbang D (D3): aturan roadblock Heat 3 yang adil. Logika murni (diuji di tests/).
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRRoadblockData
    {
        public float jarakPeringatan = 180f;  // terlihat cukup awal (§9.1)
        public float lebarCelah = 4.5f;       // celah wajib ada
        public int bountyTembus = 0;          // bounty/roadblock dibuang
        public float jedaAntarRoadblock = 45f;
        public float jedaPertama = 6f;
        public float lajuTerobos = 22f;       // m/s; di atas ini barikade bisa diterobos
    }

    public enum MRKejadianRoadblock { Tidak, Muncul, LewatCelah, Diterobos, Tertahan, Hilang }

    public class MRRoadblockLogika
    {
        public const float SetengahMobil = 0.9f, JarakBentur = 2f;
        public MRRoadblockData Data = new MRRoadblockData();
        public bool Aktif { get; private set; }
        public bool SudahDitembus { get; private set; }
        public float S { get; private set; }
        public int Arah { get; private set; } = 1;
        public int SisiCelah { get; private set; } = 1;   // +1 bahu kanan, -1 bahu kiri
        float jeda = -1f, dsLalu;
        int hitung;

        public static MRRoadblockData Muat()
        {
            var ta = Resources.Load<TextAsset>("GerbangD/roadblock");
            var d = ta != null ? JsonUtility.FromJson<MRRoadblockData>(ta.text) : null;
            if (d == null || d.jarakPeringatan < 100f || d.lebarCelah < 3f || d.bountyTembus < 0 || d.jedaAntarRoadblock < 5f)
                throw new InvalidOperationException("GerbangD/roadblock.json tidak ada / tidak valid");
            return d;
        }

        public void Reset() { Aktif = false; SudahDitembus = false; jeda = -1f; hitung = 0; }

        // batas lateral celah (pusat mobil harus di dalamnya untuk lolos)
        public bool DiCelah(float lat, float batasLat)
        {
            float tepiDalam = batasLat - Data.lebarCelah + SetengahMobil;
            return lat * SisiCelah >= tepiDalam;
        }

        public MRKejadianRoadblock Tick(float dt, bool bolehMuncul, float sPemain, float latPemain, float laju,
                                        int arahPemain, float panjang, float batasLat)
        {
            if (!MRGerbangC.Aktif) { Aktif = false; return MRKejadianRoadblock.Hilang; }
            if (!Aktif)
            {
                if (!bolehMuncul || panjang < Data.jarakPeringatan * 2f) return MRKejadianRoadblock.Tidak;
                if (jeda < 0f) jeda = Data.jedaPertama;
                jeda -= dt;
                if (jeda > 0f) return MRKejadianRoadblock.Tidak;
                Arah = arahPemain >= 0 ? 1 : -1;
                float s = sPemain + Arah * Data.jarakPeringatan;
                S = ((s % panjang) + panjang) % panjang;
                SisiCelah = hitung++ % 2 == 0 ? 1 : -1;
                Aktif = true; SudahDitembus = false;
                dsLalu = Data.jarakPeringatan;
                return MRKejadianRoadblock.Muncul;
            }

            float ds = MRPolisiGerak.Selisih(sPemain, S, panjang) * Arah;   // > 0 = masih di depan
            var hasil = MRKejadianRoadblock.Tidak;
            if (!SudahDitembus && dsLalu > JarakBentur && ds <= JarakBentur && dsLalu - ds < 30f)
            {
                if (DiCelah(latPemain, batasLat)) hasil = MRKejadianRoadblock.LewatCelah;
                else if (laju >= Data.lajuTerobos) hasil = MRKejadianRoadblock.Diterobos;
                else return MRKejadianRoadblock.Tertahan;   // dsLalu tetap di depan barikade
                SudahDitembus = true;
            }
            dsLalu = ds;
            if (ds < -60f || ds > Data.jarakPeringatan + 90f)
            {
                Aktif = false;
                jeda = Data.jedaAntarRoadblock;
                return MRKejadianRoadblock.Hilang;
            }
            return hasil;
        }
    }
}
