// =============================================================================
//  Gerbang C (C2): logika kejaran Heat 1, murni (tanpa API scene) supaya bisa
//  diuji di luar Unity seperti MRBengkelLogika/MRTrafficLogika di Gerbang B.
//
//  AMAN -> TERDETEKSI -> DIKEJAR -> LEPAS DETEKSI -> LOLOS
//                           ^            |
//                           +------------+  (terdeteksi lagi)
//  DIKEJAR + terjepit dekat polisi -> bar BUSTED penuh -> TERTANGKAP
//
//  CATATAN RUST (keputusan Idin 31 Des 2026): Heat 1 = 1-2 unit mengejar di
//  spline. Beban CPU-nya kecil, C# cukup, Rust BELUM perlu di gerbang ini.
//  Evaluasi lagi di Gerbang D (Heat 2-3: interceptor + roadblock yang harus
//  berkoordinasi) dan Gerbang E (simulasi traffic multi-distrik). Lihat
//  README.md bagian Rust.
//
//  Parameter dari Resources/GerbangC/heat1.json (angka sementara, tuning HP).
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRHeatData
    {
        public int heat = 1;
        public int unitMin = 1, unitMaks = 2;          // roadmap Fase 2: 1-2 unit
        public float radiusDeteksi = 55f;              // m, polisi "melihat" pemain
        public float radiusLepasDeteksi = 90f;         // m, di luar ini cooldown jalan
        public float cooldownDetik = 12f;              // lepas deteksi -> LOLOS
        public float radiusBusted = 14f;               // m, dekat polisi + tertahan
        public float kecepatanTertahanMaks = 4f;       // m/s, di bawah ini dianggap tertahan
        public float bustedNaikPerDetik = 0.22f;       // bar 0..1
        public float bustedTurunPerDetik = 0.35f;
        public float pengaliKecepatanPolisi = 0.97f;   // dari aiMaxSpeed arena
        public float jarakSpawnMin = 70f;              // spawn wajar, bukan teleport di depan
        public float jedaTerdeteksiDetik = 1.2f;       // TERDETEKSI sebelum jadi DIKEJAR
        public float detikUnitKedua = 20f;             // unit ke-2 menyusul setelah sekian detik dikejar
        public float jarakIkut = 6f;                   // m, posisi memepet di belakang pemain
        public float offsetSamping = 2.6f;             // m, memepet dari samping tanpa side-swipe
    }

    // Masukan per tick dari MRKontrakKejaran. Logika tidak menyentuh scene.
    public struct MRKejaranInput
    {
        public float jarakPolisiTerdekat;   // m; float.MaxValue bila tidak ada unit
        public float kecepatanPemain;       // m/s
        public bool kontrakAktif;           // kontrak kejaran sedang berjalan
        public bool targetTercapai;         // durasi target sudah dipenuhi (cooldown boleh jalan)
    }

    public class MRPolisiLogika
    {
        public MRHeatData Data = new MRHeatData();
        public MRStatusKejaran Status { get; private set; } = MRStatusKejaran.Aman;
        public float BustedBar { get; private set; }        // 0..1
        public float CooldownSisa { get; private set; }     // detik
        public float DurasiDikejar { get; private set; }    // detik, bahan bounty
        public string Alasan { get; private set; } = "";    // kenapa status terakhir berubah (§9.1)
        public float MasaAman { get; private set; }         // detik kebal busted (setelah pause)

        float jedaDeteksi;

        public bool Selesai => Status == MRStatusKejaran.Lolos || Status == MRStatusKejaran.Tertangkap;

        public void BeriMasaAman(float detik) { MasaAman = Mathf.Max(MasaAman, detik); }

        void Ganti(MRStatusKejaran s, string alasan)
        {
            Status = s;
            Alasan = alasan;
        }

        public MRStatusKejaran Tick(MRKejaranInput input, float dt)
        {
            if (!MRGerbangC.Aktif) { BustedBar = 0f; CooldownSisa = 0f; return MRStatusKejaran.Aman; }
            if (!input.kontrakAktif || Selesai || dt <= 0f) return Status;
            dt = Mathf.Min(dt, 0.1f);   // lonjakan dt (kembali dari latar belakang) tidak menghukum
            MasaAman = Mathf.Max(0f, MasaAman - dt);
            float jarak = input.jarakPolisiTerdekat;

            switch (Status)
            {
                case MRStatusKejaran.Aman:
                    if (jarak <= Data.radiusDeteksi)
                    {
                        jedaDeteksi = Data.jedaTerdeteksiDetik;
                        Ganti(MRStatusKejaran.Terdeteksi, "Polisi melihat mobilmu");
                    }
                    break;

                case MRStatusKejaran.Terdeteksi:
                    jedaDeteksi -= dt;
                    if (jedaDeteksi <= 0f) Ganti(MRStatusKejaran.Dikejar, "Pengejaran dimulai");
                    break;

                case MRStatusKejaran.Dikejar:
                    DurasiDikejar += dt;
                    if (jarak > Data.radiusLepasDeteksi)
                    {
                        CooldownSisa = Data.cooldownDetik;
                        Ganti(MRStatusKejaran.LepasDeteksi, "Kamu keluar dari jangkauan pandang polisi");
                    }
                    break;

                case MRStatusKejaran.LepasDeteksi:
                    if (jarak <= Data.radiusDeteksi)
                    {
                        CooldownSisa = 0f;
                        Ganti(MRStatusKejaran.Dikejar, "Terdeteksi lagi!");
                        break;
                    }
                    // sebelum durasi target, radio polisi masih memantau: cooldown ditahan
                    if (!input.targetTercapai) break;
                    CooldownSisa = Mathf.Max(0f, CooldownSisa - dt);
                    if (CooldownSisa <= 0f) Ganti(MRStatusKejaran.Lolos, "Jejakmu hilang");
                    break;
            }

            // BUSTED: wajib DEKAT polisi dan tertahan. Pelan saat menikung jauh dari polisi aman.
            bool terjepit = Status == MRStatusKejaran.Dikejar && MasaAman <= 0f
                && jarak <= Data.radiusBusted && input.kecepatanPemain <= Data.kecepatanTertahanMaks;
            BustedBar = Mathf.Clamp01(BustedBar + (terjepit ? Data.bustedNaikPerDetik : -Data.bustedTurunPerDetik) * dt);
            if (BustedBar >= 1f) Ganti(MRStatusKejaran.Tertangkap, "Terjepit dan berhenti di dekat polisi");

            return Status;
        }

        public void Reset()
        {
            Status = MRStatusKejaran.Aman;
            BustedBar = 0f;
            CooldownSisa = 0f;
            DurasiDikejar = 0f;
            MasaAman = 0f;
            jedaDeteksi = 0f;
            Alasan = "";
        }
    }
}
