// =============================================================================
//  Gerbang E (E10): kerusakan bodi DIMATIKAN TOTAL atas perintah Idin
//  (1 Jan 2027): tabrakan tidak merusak mobil — tidak ada visual rusak,
//  tidak ada biaya repair, tidak ada penurunan performa. Field save
//  damageArea tetap ada (save lama aman) tapi selalu dinolkan/diabaikan.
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
        public const bool Aktif = false;   // fitur kerusakan dimatikan total
        public const float PenaltiMaks = 0f;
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

        public MRTingkatDamage Nilai(MRDamageData d, float kecepatanRelatif) =>
            MRTingkatDamage.Utuh;   // tabrakan sekeras apa pun: bodi tetap utuh

        public void Tick(float dt) { jedaSisa = Mathf.Max(0f, jedaSisa - dt); }
        public void MulaiJeda(MRDamageData d) { jedaSisa = d != null ? d.jedaDetik : 0.6f; }

        // x = arah kanan mobil, y = arah depan mobil menuju titik kontak
        public static MRAreaDamage AreaDari(float x, float y) =>
            Mathf.Abs(y) >= Mathf.Abs(x) ? (y >= 0f ? MRAreaDamage.Depan : MRAreaDamage.Belakang)
                                         : (x >= 0f ? MRAreaDamage.Kanan : MRAreaDamage.Kiri);

        // true bila tingkat suatu area naik
        public bool Benturan(MRDamageData d, float kecepatanRelatif, float x, float y)
        {
            for (int i = 0; i < 4; i++) Area[i] = MRTingkatDamage.Utuh;
            return false;
        }

        public void Muat(int car)
        {
            // kerusakan lama di save dibersihkan, tidak pernah ditampilkan lagi
            var s = GameSave.Data.damageArea;
            for (int i = 0; i < 4; i++) { Area[i] = MRTingkatDamage.Utuh; if (s != null && car * 4 + i < s.Length) s[car * 4 + i] = 0; }
        }

        public void Tulis(int car)
        {
            var s = GameSave.Data.damageArea;
            for (int i = 0; i < 4; i++) s[car * 4 + i] = 0;
        }

        static int Jumlah(int car)
        {
            int n = 0;
            for (int i = 0; i < 4; i++) n += GameSave.Data.damageArea[car * 4 + i];
            return n;
        }

        public static int BiayaRepair(MRDamageData d, int car) => 0;   // tidak ada biaya repair

        public static float PengaliPerforma(MRDamageData d, int car) => 1f;   // performa tidak pernah turun

        public static bool Perbaiki(MRDamageData d, int car, out string pesan)
        {
            var s = GameSave.Data;
            for (int i = 0; i < 4; i++) if (s.damageArea != null && car * 4 + i < s.damageArea.Length) s.damageArea[car * 4 + i] = 0;
            pesan = "Bodi selalu utuh. Fitur kerusakan dimatikan.";
            return false;
        }
    }
}
