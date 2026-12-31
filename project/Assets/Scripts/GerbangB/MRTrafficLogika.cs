// =============================================================================
//  Midnight Rush - Gerbang B (B2): AI traffic santai (tanpa objek scene).
//  Bukan lawan balap: kecepatan 8-14 m/s, jaga jarak, pindah lajur bila aman.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRTrafficData
    {
        public float jarakMinAntarTraffic = 18f, jarakReaksiKePemain = 12f;
        public float kecepatanMin = 8f, kecepatanMaks = 14f;
        public int[] jumlahPerKualitas = { 3, 5, 7 };
        public float[] lanePilihan = { -3.2f, 0f, 3.2f };
    }

    public class MRTrafficState
    {
        public float S, Speed, Desired, Lane, LaneTarget;
    }

    public class MRTrafficLogika
    {
        public const float JarakKeras = 7f;    // jarak pusat-ke-pusat minimum dalam satu lajur
        const float LebarSelajur = 2.4f;

        public readonly List<MRTrafficState> Mobil = new List<MRTrafficState>();
        public readonly MRTrafficData Data;
        public float Panjang { get; private set; }

        public MRTrafficLogika(MRTrafficData data) { Data = data ?? new MRTrafficData(); }

        float Bungkus(float v) => ((v % Panjang) + Panjang) % Panjang;

        public void Isi(float panjang, int jumlah, float sPemain, System.Random rng)
        {
            Panjang = panjang;
            Mobil.Clear();
            float mulai = 45f, ruang = panjang - 90f;   // tidak muncul tepat di dekat pemain
            for (int i = 0; i < jumlah; i++)
            {
                float v = Mathf.Lerp(Data.kecepatanMin, Data.kecepatanMaks, (float)rng.NextDouble());
                float lane = Data.lanePilihan[rng.Next(Data.lanePilihan.Length)];
                Mobil.Add(new MRTrafficState
                {
                    S = Bungkus(sPemain + mulai + ruang * i / Mathf.Max(1, jumlah)),
                    Speed = v, Desired = v, Lane = lane, LaneTarget = lane,
                });
            }
        }

        static bool Selajur(float a, float b) => Mathf.Abs(a - b) < LebarSelajur;

        // jarak ke rintangan terdekat di depan pada lajur yang sama
        float Celah(int i, float sPemain, float latPemain)
        {
            var m = Mobil[i];
            float celah = Panjang;
            for (int j = 0; j < Mobil.Count; j++)
            {
                if (j == i) continue;
                var o = Mobil[j];
                if (Selajur(m.Lane, o.Lane) || Selajur(m.Lane, o.LaneTarget))
                    celah = Mathf.Min(celah, Bungkus(o.S - m.S));
            }
            if (Selajur(m.Lane, latPemain)) celah = Mathf.Min(celah, Bungkus(sPemain - m.S));
            return celah;
        }

        bool LajurAman(int i, float lane, float sPemain, float latPemain)
        {
            var m = Mobil[i];
            for (int j = 0; j < Mobil.Count; j++)
            {
                if (j == i) continue;
                var o = Mobil[j];
                if (!Selajur(lane, o.Lane) && !Selajur(lane, o.LaneTarget)) continue;
                float d = Bungkus(o.S - m.S);
                if (d < 14f || d > Panjang - 14f) return false;
            }
            float p = Bungkus(sPemain - m.S);
            return !(Selajur(lane, latPemain) && (p < 14f || p > Panjang - 14f));
        }

        void CariLajur(int i, float sPemain, float latPemain)
        {
            var m = Mobil[i];
            if (Mathf.Abs(m.Lane - m.LaneTarget) > 0.05f) return;   // sedang pindah
            foreach (var l in Data.lanePilihan)
            {
                if (Mathf.Abs(l - m.Lane) < 0.5f || Mathf.Abs(l - m.Lane) > 3.5f) continue;   // hanya lajur sebelah
                if (!LajurAman(i, l, sPemain, latPemain)) continue;
                m.LaneTarget = l;
                return;
            }
        }

        public void Tick(float dt, float sPemain, float latPemain)
        {
            for (int i = 0; i < Mobil.Count; i++)
            {
                var m = Mobil[i];
                float celah = Celah(i, sPemain, latPemain);
                float target = m.Desired;
                if (celah < Data.jarakMinAntarTraffic)
                {
                    target *= Mathf.Clamp01((celah - JarakKeras - 1f) / (Data.jarakMinAntarTraffic - JarakKeras - 1f));
                    CariLajur(i, sPemain, latPemain);
                }
                float belakang = Bungkus(m.S - sPemain);   // pemain di belakang traffic
                if (belakang < Data.jarakReaksiKePemain && Selajur(m.Lane, latPemain))
                    CariLajur(i, sPemain, latPemain);

                m.Speed = Mathf.MoveTowards(m.Speed, target, (target > m.Speed ? 4f : 14f) * dt);
                float maju = Mathf.Min(m.Speed * dt, Mathf.Max(0f, celah - JarakKeras));
                m.S = Bungkus(m.S + maju);
                m.Lane = Mathf.MoveTowards(m.Lane, m.LaneTarget, 1.6f * dt);
            }
        }
    }
}
