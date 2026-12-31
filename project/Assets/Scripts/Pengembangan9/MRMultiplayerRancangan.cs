// =============================================================================
//  Pengembangan 9 (F12): multiplayer — RANCANGAN + logika sesi murni, TANPA
//  netcode/transport/server. Rancangan: docs/RANCANGAN-CLOUD-MULTIPLAYER.md.
//  Single-player tidak memanggil apa pun dari file ini.
// =============================================================================
using System;
using System.Collections.Generic;

namespace MidnightRush
{
    public enum MRStatusSesiMulti { Menunggu, HitungMundur, Balapan, Selesai, Putus }

    [Serializable]
    public class MRSesiMultiData
    {
        public string mode = "duel"; public int pemainMaks = 2;
        public float batasPutusDetik = 15f; public float hitungMundurDetik = 3f;
    }

    public class MRSesiMulti
    {
        class Pemain { public bool putus; public float lamaPutus; public float waktu = -1f; public bool gugur; }
        readonly Dictionary<string, Pemain> pemain = new Dictionary<string, Pemain>();
        readonly HashSet<string> hadiahDiklaim = new HashSet<string>();
        readonly MRSesiMultiData data;
        float mundur;
        public MRStatusSesiMulti Status { get; private set; } = MRStatusSesiMulti.Menunggu;

        public MRSesiMulti(MRSesiMultiData d) { data = d ?? new MRSesiMultiData(); }

        public bool Gabung(string id)
        {
            if (Status != MRStatusSesiMulti.Menunggu || string.IsNullOrEmpty(id) || pemain.ContainsKey(id) || pemain.Count >= data.pemainMaks) return false;
            pemain[id] = new Pemain();
            return true;
        }

        public bool Mulai()
        {
            if (Status != MRStatusSesiMulti.Menunggu || !MRMultiplayerRancangan.BolehMulai(data, pemain.Count)) return false;
            Status = MRStatusSesiMulti.HitungMundur; mundur = data.hitungMundurDetik;
            return true;
        }

        public void Putus(string id) { if (pemain.TryGetValue(id, out var p) && !p.gugur) { p.putus = true; p.lamaPutus = 0f; } }
        public void Sambung(string id) { if (pemain.TryGetValue(id, out var p) && !p.gugur) p.putus = false; }

        public bool Finis(string id, float waktu)
        {
            if (Status != MRStatusSesiMulti.Balapan || waktu <= 0f || !pemain.TryGetValue(id, out var p) || p.gugur || p.putus || p.waktu > 0f) return false;
            p.waktu = waktu;
            CekSelesai();
            return true;
        }

        public void Tick(float dt)
        {
            if (Status == MRStatusSesiMulti.HitungMundur && (mundur -= dt) <= 0f) Status = MRStatusSesiMulti.Balapan;
            foreach (var p in pemain.Values)
                if (p.putus && !p.gugur && (p.lamaPutus += dt) >= data.batasPutusDetik) p.gugur = true;
            if (Status == MRStatusSesiMulti.Balapan) CekSelesai();
        }

        void CekSelesai()
        {
            foreach (var p in pemain.Values) if (!p.gugur && p.waktu <= 0f) return;
            Status = MRStatusSesiMulti.Selesai;
        }

        // null bila belum selesai atau tak ada yang finis
        public string Pemenang()
        {
            if (Status != MRStatusSesiMulti.Selesai) return null;
            string id = null; float terbaik = float.MaxValue;
            foreach (var kv in pemain)
                if (!kv.Value.gugur && kv.Value.waktu > 0f && kv.Value.waktu < terbaik) { id = kv.Key; terbaik = kv.Value.waktu; }
            return id;
        }

        // anti duplikasi: satu hadiah per sesi (versi online wajib divalidasi server)
        public bool KlaimHadiah(string id) => id != null && id == Pemenang() && hadiahDiklaim.Add("hadiah");
    }

    public static class MRMultiplayerRancangan
    {
        public static bool BolehMulai(MRSesiMultiData d, int pemainSiap) =>
            d != null && pemainSiap >= 2 && pemainSiap <= d.pemainMaks;
        public static MRStatusSesiMulti SetelahPutus(float detikPutus, MRSesiMultiData d) =>
            detikPutus >= d.batasPutusDetik ? MRStatusSesiMulti.Selesai : MRStatusSesiMulti.Putus;
    }
}
