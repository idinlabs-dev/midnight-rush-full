// =============================================================================
//  Gerbang E (E10): PROTOTYPE kerusakan bodi per area.
//  Default mode visual saja (performa tidak berubah). Repair di garasi/bengkel
//  (bengkel tetap tertutup saat dikejar, jadi repair tidak menghapus polisi).
//  Data: Resources/GerbangE/damage.json.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public enum MRAreaDamage { Depan, Belakang, Kiri, Kanan }
    public enum MRTingkatDamage { Utuh, Ringan, Sedang, Berat }

    [Serializable]
    public class MRDamageData
    {
        public float ambangRingan = 4f;
        public float ambangSedang = 9f;
        public float ambangBerat = 15f;
        public float jedaDetik = 0.6f;
        public int maksObjekFisika = 6;
        public int biayaRepairPenuh = 600;
        public bool modeVisualSaja = true;
    }

    public class MRDamageBodi
    {
        public const float PenaltiMaks = 0.08f;
        public readonly MRTingkatDamage[] Area = new MRTingkatDamage[4];
        float jedaSisa;

        public static MRDamageData MuatData()
        {
            var ta = Resources.Load<TextAsset>("GerbangE/damage");
            MRDamageData d = null;
            try { if (ta != null) d = JsonUtility.FromJson<MRDamageData>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[MR_DAMAGE] " + e.Message); }
            return d ?? new MRDamageData();
        }

        public MRTingkatDamage Nilai(MRDamageData d, float kecepatanRelatif)
        {
            if (d == null || jedaSisa > 0f) return MRTingkatDamage.Utuh;
            if (kecepatanRelatif >= d.ambangBerat) return MRTingkatDamage.Berat;
            if (kecepatanRelatif >= d.ambangSedang) return MRTingkatDamage.Sedang;
            if (kecepatanRelatif >= d.ambangRingan) return MRTingkatDamage.Ringan;
            return MRTingkatDamage.Utuh;
        }

        public void Tick(float dt) { jedaSisa = Mathf.Max(0f, jedaSisa - dt); }
        public void MulaiJeda(MRDamageData d) { jedaSisa = d != null ? d.jedaDetik : 0.6f; }

        // x = arah kanan mobil, y = arah depan mobil menuju titik kontak
        public static MRAreaDamage AreaDari(float x, float y) =>
            Mathf.Abs(y) >= Mathf.Abs(x) ? (y >= 0f ? MRAreaDamage.Depan : MRAreaDamage.Belakang)
                                         : (x >= 0f ? MRAreaDamage.Kanan : MRAreaDamage.Kiri);

        // true bila tingkat suatu area naik
        public bool Benturan(MRDamageData d, float kecepatanRelatif, float x, float y)
        {
            var t = Nilai(d, kecepatanRelatif);
            if (t == MRTingkatDamage.Utuh) return false;
            MulaiJeda(d);
            int a = (int)AreaDari(x, y);
            if (t <= Area[a]) return false;
            Area[a] = t;
            return true;
        }

        public void Muat(int car)
        {
            var s = GameSave.Data.damageArea;
            for (int i = 0; i < 4; i++) Area[i] = (MRTingkatDamage)Mathf.Clamp(s[car * 4 + i], 0, 3);
        }

        public void Tulis(int car)
        {
            var s = GameSave.Data.damageArea;
            for (int i = 0; i < 4; i++) s[car * 4 + i] = (int)Area[i];
        }

        static int Jumlah(int car)
        {
            int n = 0;
            for (int i = 0; i < 4; i++) n += GameSave.Data.damageArea[car * 4 + i];
            return n;
        }

        public static int BiayaRepair(MRDamageData d, int car) =>
            Jumlah(car) == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(d.biayaRepairPenuh * Jumlah(car) / 12f));

        public static float PengaliPerforma(MRDamageData d, int car) =>
            d.modeVisualSaja ? 1f : 1f - Mathf.Min(PenaltiMaks, Jumlah(car) * 0.01f);

        public static bool Perbaiki(MRDamageData d, int car, out string pesan)
        {
            var s = GameSave.Data;
            int biaya = BiayaRepair(d, car);
            if (biaya == 0) { pesan = "Bodi masih utuh."; return false; }
            if (s.coins < biaya) { pesan = $"Koin kurang {biaya - s.coins:N0}. Mobil tetap bisa dipakai."; return false; }
            var lama = (int[])s.damageArea.Clone();
            s.coins -= biaya;
            for (int i = 0; i < 4; i++) s.damageArea[car * 4 + i] = 0;
            if (!GameSave.Store()) { s.coins += biaya; s.damageArea = lama; pesan = "Gagal menyimpan. Koin tidak dipotong."; return false; }
            pesan = $"Bodi diperbaiki (-{biaya:N0} koin).";
            return true;
        }
    }
}
