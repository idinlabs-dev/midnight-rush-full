// Gerbang D (D6 sprint A-B, D7 checkpoint/time trial): data, aturan, dan hadiah
// anti klaim ganda. Logika murni (diuji di tests/).
using System;
using UnityEngine;

namespace MidnightRush
{
    public enum MRJenisTantangan { Tidak, Sprint, TimeTrial }

    [Serializable]
    public class MRSprintData
    {
        public string nama = "SPRINT";
        public int arena = 4;   // Cikampek-Purwakarta
        public float jarakMeter = 3000f;
        public int hadiahKoin = 1500;
    }

    [Serializable]
    public class MRTimeTrialData
    {
        public string nama = "TIME TRIAL";
        public int arena = 4;   // Cikampek-Purwakarta
        public float jarakMeter = 3600f;
        public int jumlahCheckpoint = 6;          // termasuk finish
        public float waktuAwalDetik = 45f;
        public float bonusPerCheckpointDetik = 12f;
        public float bonusMaksDetik = 60f;
        public int hadiahKoin = 1500;
        public int koinPerDetikSisa = 30;
        public int detikSisaMaks = 20;            // bonus sisa waktu dibatasi (§10)
    }

    [Serializable]
    public class MRTantanganData
    {
        public MRSprintData[] sprint;
        public MRTimeTrialData[] timeTrial;
    }

    public static class MRTantangan
    {
        public static MRSprintData Sprint { get; private set; }
        public static MRTimeTrialData TimeTrial { get; private set; }
        static int sesi, sesiSelesai;

        public static void MuatData()
        {
            var ta = Resources.Load<TextAsset>("GerbangD/sprint-timetrial");
            var d = ta != null ? JsonUtility.FromJson<MRTantanganData>(ta.text) : null;
            if (d == null || d.sprint == null || d.sprint.Length == 0 || d.timeTrial == null || d.timeTrial.Length == 0)
                throw new InvalidOperationException("GerbangD/sprint-timetrial.json tidak ada / rusak");
            var s = d.sprint[0]; var t = d.timeTrial[0];
            if (s.arena != Bootstrap.ArenaCikampek || s.jarakMeter < 500f || s.hadiahKoin < 0
                || t.arena != Bootstrap.ArenaCikampek || t.jarakMeter < 500f || t.jumlahCheckpoint < 1
                || t.waktuAwalDetik <= 0f || t.hadiahKoin < 0 || t.koinPerDetikSisa < 0 || t.detikSisaMaks < 0)
                throw new InvalidOperationException("sprint-timetrial.json: nilai tidak valid");
            Sprint = s; TimeTrial = t;
        }

        public static int MulaiSesi() => ++sesi;

        // sukses: koin + 1 kemenangan dalam satu penulisan; gagal tulis = dibatalkan
        public static bool Klaim(int token, int koin)
        {
            if (token != sesi || token == sesiSelesai) return false;
            var d = GameSave.Data;
            int koinLama = d.coins, winsLama = d.wins;
            d.coins += koin; d.wins += 1;
            if (!GameSave.Store()) { d.coins = koinLama; d.wins = winsLama; return false; }
            sesiSelesai = token;
            return true;
        }
    }

    public class MRTimeTrialLogika
    {
        public MRTimeTrialData Data;
        public float Sisa { get; private set; }
        public int CheckpointLewat { get; private set; }
        public float BonusTerpakai { get; private set; }
        public bool Berhasil { get; private set; }
        public bool Gagal { get; private set; }
        public bool Selesai => Berhasil || Gagal;

        public MRTimeTrialLogika(MRTimeTrialData data) { Data = data; Sisa = data.waktuAwalDetik; }

        public float JarakCheckpoint(int nomor) => Data.jarakMeter * nomor / Data.jumlahCheckpoint;   // 1..n

        public int HadiahKoin => Data.hadiahKoin + Mathf.Min(Data.detikSisaMaks, Mathf.FloorToInt(Sisa)) * Data.koinPerDetikSisa;

        // true bila ada checkpoint baru dilewati
        public bool Tick(float dt, float jarakDitempuh)
        {
            if (Selesai) return false;
            bool baru = false;
            while (CheckpointLewat < Data.jumlahCheckpoint && jarakDitempuh >= JarakCheckpoint(CheckpointLewat + 1))
            {
                CheckpointLewat++;
                baru = true;
                if (CheckpointLewat == Data.jumlahCheckpoint) { Berhasil = true; return true; }
                float bonus = Mathf.Min(Data.bonusPerCheckpointDetik, Data.bonusMaksDetik - BonusTerpakai);
                BonusTerpakai += bonus;
                Sisa += bonus;
            }
            Sisa = Mathf.Max(0f, Sisa - dt);
            if (Sisa <= 0f) Gagal = true;
            return baru;
        }
    }
}
