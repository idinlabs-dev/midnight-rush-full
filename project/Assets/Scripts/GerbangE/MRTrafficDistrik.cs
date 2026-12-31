// =============================================================================
//  Gerbang E (E3): traffic per distrik di atas MRTrafficLogika lama.
//  Data: Resources/GerbangE/traffic-distrik.json. Keputusan Rust: opsi A (C#).
//  Frame time maksimum dicatat ([MR_TRAFFIC]) untuk diukur di HP.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRTrafficDistrikData
    {
        public string distrik;
        public float kecepatanMin, kecepatanMaks, jarakMinAntarTraffic, jarakReaksiKePemain;
        public float[] lanePilihan;
        public bool berhentiWajar;
    }

    [Serializable]
    public class MRTrafficDistrikKatalog { public MRTrafficDistrikData[] traffic; }

    public static class MRTrafficDistrik
    {
        static MRTrafficDistrikKatalog katalog;

        public static void MuatKatalog()
        {
            katalog = null;
            var ta = Resources.Load<TextAsset>("GerbangE/traffic-distrik");
            try { if (ta != null) katalog = JsonUtility.FromJson<MRTrafficDistrikKatalog>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[MR_TRAFFIC] " + e.Message); }
        }

        public static MRTrafficData Untuk(MRDistrikId d, out bool berhentiWajar)
        {
            var hasil = new MRTrafficData();
            berhentiWajar = false;
            MRTrafficDistrikData x = null;
            if (katalog != null && katalog.traffic != null)
                foreach (var e in katalog.traffic) if (e != null && e.distrik == MRDistrik.IdTeks(d)) x = e;
            if (x != null && x.kecepatanMin > 0f && x.kecepatanMaks >= x.kecepatanMin && x.lanePilihan != null && x.lanePilihan.Length > 0)
            {
                hasil.kecepatanMin = x.kecepatanMin;
                hasil.kecepatanMaks = x.kecepatanMaks;
                hasil.jarakMinAntarTraffic = Mathf.Max(MRTrafficLogika.JarakKeras + 2f, x.jarakMinAntarTraffic);
                hasil.jarakReaksiKePemain = x.jarakReaksiKePemain;
                hasil.lanePilihan = x.lanePilihan;
                berhentiWajar = x.berhentiWajar;
            }
            hasil.jumlahPerKualitas = new[] { MRDistrik.JumlahTraffic(d, 0), MRDistrik.JumlahTraffic(d, 1), MRDistrik.JumlahTraffic(d, 2) };
            return hasil;
        }
    }

    // sesekali satu unit (jauh dari pemain) berhenti sebentar, lalu jalan lagi
    public class MRBerhentiWajar
    {
        public const float JarakAman = 45f, DetikBerhenti = 2.8f;
        float jeda = 8f, sisa, desiredAsli;
        MRTrafficState unit;

        public bool AdaYangBerhenti => unit != null;

        public void Tick(float dt, MRTrafficLogika logika, float sPemain, System.Random rng)
        {
            if (logika == null || logika.Mobil.Count == 0) return;
            if (unit != null)
            {
                sisa -= dt;
                if (sisa > 0f) return;
                unit.Desired = desiredAsli;
                unit = null;
                jeda = 7f + (float)rng.NextDouble() * 7f;
                return;
            }
            jeda -= dt;
            if (jeda > 0f) return;
            var c = logika.Mobil[rng.Next(logika.Mobil.Count)];
            if (Mathf.Abs(MRPolisiGerak.Selisih(sPemain, c.S, logika.Panjang)) < JarakAman) { jeda = 1f; return; }
            unit = c; desiredAsli = c.Desired; c.Desired = 0f; sisa = DetikBerhenti;
        }
    }
}
