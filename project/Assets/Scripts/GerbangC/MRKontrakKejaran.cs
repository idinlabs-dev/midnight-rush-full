// =============================================================================
//  Gerbang C (C6): SATU kontrak kejaran (roadmap §10, §15 C): bertahan dikejar
//  selama durasi target, lalu lolos (cooldown selesai).
//
//  Aturan durasi target: sebelum target tercapai, cooldown DITAHAN (radio
//  polisi masih memantau) dan unit boleh menyusul lebih cepat. Jadi kontrak
//  tidak bisa "gagal diam-diam" karena pemain ngebut, dan tidak bisa dipanen
//  dengan kabur di detik pertama.
//
//  Data: Resources/GerbangC/kontrak-kejaran.json + heat1.json.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRKontrakData
    {
        public string nama = "KONTRAK KEJARAN";
        public float durasiTargetDetik = 60f;   // bertahan dikejar selama ini
        public int heat = 1;
        public float detikNaikHeat2 = 25f;   // Gerbang D: Heat 1 -> 2 bila sudah terbuka
        public int arena = 4;                   // Cikampek-Purwakarta
    }

    public class MRKontrakKejaran : MonoBehaviour
    {
        public bool Aktif { get; private set; }
        public float DurasiDikejar => logika.DurasiDikejar;
        public float SisaTarget => Mathf.Max(0f, Data.durasiTargetDetik - logika.DurasiDikejar);
        public MRKontrakData Data { get; private set; } = new MRKontrakData();
        public MRPolisiLogika Logika => logika;
        // Gerbang D
        public readonly MRHeatEskalasi Eskalasi = new MRHeatEskalasi();
        public readonly MRRoadblockLogika Roadblock = new MRRoadblockLogika();
        public int BonusRoadblock { get; private set; }
        public int RoadblockLewat { get; private set; }
        public System.Func<bool> SyaratTambahan;      // P9 F3: cooldown ditahan sampai terpenuhi
        bool SyaratOk => SyaratTambahan == null || SyaratTambahan();
        public void TambahBonus(int bounty) { }   // bounty dibuang
        // P9 F3/F6: heat awal minimum, tetap dalam batas Heat 3
        public void HeatMinimal(int heat, float sPemain, int arahPemain)
        {
            if (!MRGerbangC.Aktif || !Aktif) return;   // Heat dibuang
            Eskalasi.Minimal(heat);
            TerapkanHeat();
            MRGerbangC.Heat = Eskalasi.Heat;
            var lanjut = MRHeatLanjut.Untuk(Eskalasi.Heat);
            while (lanjut != null && unit.Count < Mathf.Clamp(lanjut.unitMin, 1, 4)) TambahUnit(sPemain, arahPemain);
        }
        float jedaSpawn;
        MRHeatData dataGerak;   // salinan heat1 dengan pengali laju heat aktif
        readonly List<MRUnitPolisi> unitLogika = new List<MRUnitPolisi>();
        public MRHasilKejaran Hasil { get; private set; }
        public bool GagalSimpan { get; private set; }
        public IReadOnlyList<MRPolisi> Unit => unit;

        readonly MRPolisiLogika logika = new MRPolisiLogika();
        readonly List<MRPolisi> unit = new List<MRPolisi>();
        int tokenSesi;
        Transform induk;
        Spline spline;
        AudioSource sirine;
        bool sirineNyala;

        static T Muat<T>(string path) where T : class
        {
            var ta = Resources.Load<TextAsset>(path);
            var d = ta != null ? JsonUtility.FromJson<T>(ta.text) : null;
            if (d == null) throw new InvalidOperationException(path + ".json tidak ada / rusak");
            return d;
        }

        public void MuatData()
        {
            Data = Muat<MRKontrakData>("GerbangC/kontrak-kejaran");
            logika.Data = Muat<MRHeatData>("GerbangC/heat1");
        }

        // hanya dari JELAJAH; false bila tidak bisa dimulai
        public bool TerimaKontrak(Transform indukScene, Spline jalan, float sPemain, int arahPemain)
        {
            if (!MRGerbangC.Aktif) return false;   // kontrak kejaran dibuang total
            if (Aktif || !MRGerbangB.SedangJelajah || jalan == null) return false;
            Bersihkan();
            MuatData();
            MRBounty.MuatData();
            induk = indukScene;
            spline = jalan;
            tokenSesi = MRBounty.MulaiSesi();
            MRHeatLanjut.MuatData();
            Roadblock.Data = MRRoadblockLogika.Muat();
            Roadblock.Reset();
            BonusRoadblock = 0;
            RoadblockLewat = 0;
            SyaratTambahan = null;
            Eskalasi.Mulai(MRKarierLanjut.HeatTerbuka(), Data.detikNaikHeat2);
            dataGerak = Muat<MRHeatData>("GerbangC/heat1");
            TerapkanHeat();
            MRGerbangC.Heat = Eskalasi.Heat;
            MRGerbangC.KontrakAktif = true;
            Aktif = true;
            var lanjut = MRHeatLanjut.Untuk(Eskalasi.Heat);
            int jumlah = Mathf.Clamp(lanjut != null ? lanjut.unitMin : logika.Data.unitMin, 1, 4);
            for (int i = 0; i < jumlah; i++) TambahUnit(sPemain, arahPemain);
            NyalakanSirine(true);
            return true;
        }

        // Gerbang E (E2): pindah distrik. Status, heat, waktu, dan bounty dipertahankan.
        public void PindahJalan(Transform indukScene, Spline jalan, float sPemain, int arahPemain)
        {
            if (!MRGerbangC.Aktif || !Aktif) return;
            int jumlah = unit.Count;
            foreach (var u in unit) if (u != null) u.Bubarkan();
            unit.Clear();
            induk = indukScene;
            spline = jalan;
            Roadblock.Reset();
            for (int i = 0; i < jumlah; i++) TambahUnit(sPemain, arahPemain);
            BeriMasaAman(3f);
        }

        void TerapkanHeat()
        {
            var lanjut = MRHeatLanjut.Untuk(Eskalasi.Heat);
            dataGerak.pengaliKecepatanPolisi = lanjut != null ? lanjut.pengaliKecepatanPolisi : logika.Data.pengaliKecepatanPolisi;
        }

        void TambahUnit(float sPemain, int arahPemain)
        {
            if (!MRGerbangC.Aktif) return;   // polisi tidak pernah spawn
            var peran = MRPolisiKoordinasi.PeranUntuk(unit.Count, Eskalasi.Heat);
            unit.Add(MRPolisi.Bangun(induk, spline, sPemain, arahPemain, unit.Count, dataGerak, peran));
            jedaSpawn = 5f;   // unit menyusul satu per satu
        }

        int UnitDiinginkan()
        {
            var lanjut = MRHeatLanjut.Untuk(Eskalasi.Heat);
            if (lanjut == null)
                return logika.DurasiDikejar >= logika.Data.detikUnitKedua ? Mathf.Min(logika.Data.unitMaks, 2) : logika.Data.unitMin;
            return MRPolisiKoordinasi.UnitDiinginkan(lanjut.unitMin, lanjut.unitMaks, Eskalasi.DurasiDiHeat, 15f);
        }

        // bounty sesi tampil = yang akan sah bila LOLOS (tanpa bonus lolos)
        int BountyBerjalan() =>
            Mathf.RoundToInt(MRBounty.HitungBountySesi(logika.DurasiDikejar) * Eskalasi.PengaliBounty) + BonusRoadblock;

        public MRKejadianRoadblock TickRoadblock(float dt, MRKonteksKejar k)
        {
            if (!MRGerbangC.Aktif) { Roadblock.Reset(); return MRKejadianRoadblock.Hilang; }
            var lanjut = MRHeatLanjut.Untuk(Eskalasi.Heat);
            bool boleh = Aktif && lanjut != null && lanjut.roadblock && logika.Status == MRStatusKejaran.Dikejar;
            var e = Roadblock.Tick(dt, boleh, k.sPemain, k.latPemain, k.lajuPemain, k.arahPemain, k.panjang, k.batasLat);
            if (e == MRKejadianRoadblock.LewatCelah || e == MRKejadianRoadblock.Diterobos)
            {
                BonusRoadblock += Roadblock.Data.bountyTembus;
                RoadblockLewat++;
                MRGerbangC.BountySesi = BountyBerjalan();
            }
            return e;
        }

        public float JarakTerdekat(float sPemain, float latPemain)
        {
            float j = float.MaxValue;
            foreach (var u in unit) j = Mathf.Min(j, MRPolisiGerak.Jarak(u.Unit, sPemain, latPemain, spline.Length));
            return j;
        }

        // satu titik update, dipanggil dari UpdateJelajah
        public MRStatusKejaran Tick(float dt, MRKonteksKejar konteks, IList<Vector2> hambatan)
        {
            if (!MRGerbangC.Aktif) { MRGerbangC.ResetSesi(); return MRStatusKejaran.Aman; }
            if (!Aktif) return logika.Status;
            konteks.bantuKejar = logika.DurasiDikejar < Data.durasiTargetDetik || !SyaratOk;
            unitLogika.Clear();
            var heatData = MRHeatLanjut.Untuk(Eskalasi.Heat);
            foreach (var u in unit)
            {
                MRPolisiKoordinasi.UpdateManuver(u.Unit, dt, MRPolisiGerak.Jarak(u.Unit, konteks.sPemain, konteks.latPemain, konteks.panjang),
                    heatData, () => UnityEngine.Random.value);
                u.Tick(dt, konteks, hambatan);
                unitLogika.Add(u.Unit);
            }
            MRPolisiKoordinasi.Pisahkan(unitLogika, konteks.panjang, konteks.batasLat);

            var sebelum = logika.Status;
            float jarak = JarakTerdekat(konteks.sPemain, konteks.latPemain);
            var status = logika.Tick(new MRKejaranInput
            {
                jarakPolisiTerdekat = jarak,
                kecepatanPemain = konteks.lajuPemain,
                kontrakAktif = true,
                targetTercapai = logika.DurasiDikejar >= Data.durasiTargetDetik && SyaratOk,
            }, dt);
            MRGerbangC.Status = status;
            if (Eskalasi.Tick(Mathf.Min(dt, 0.1f), status == MRStatusKejaran.Dikejar))
            {
                TerapkanHeat();
                MRGerbangC.Heat = Eskalasi.Heat;
            }
            MRGerbangC.BountySesi = BountyBerjalan();

            jedaSpawn -= dt;
            if (status == MRStatusKejaran.Dikejar && jedaSpawn <= 0f && unit.Count < UnitDiinginkan())
                TambahUnit(konteks.sPemain, konteks.arahPemain);

            if (status != sebelum && status == MRStatusKejaran.Terdeteksi) MRAudioKejaran.Terdeteksi?.Invoke();
            if (sirine != null)
                sirine.volume = Mathf.Lerp(0.22f, 0.04f, Mathf.Clamp01(jarak / 90f));
            if (logika.Selesai) Akhiri();
            return status;
        }

        void Akhiri()
        {
            Aktif = false;
            MRGerbangC.KontrakAktif = false;
            NyalakanSirine(false);
            SimpanHasil();
            if (logika.Status == MRStatusKejaran.Lolos)
            {
                MRAudioKejaran.Lolos?.Invoke();
                BubarkanUnit();   // Tertangkap: unit tetap terlihat sampai layar hasil ditutup
            }
            else MRAudioKejaran.Tertangkap?.Invoke();
        }

        // token sama tidak pernah dibayar dua kali; boleh diulang hanya bila penulisan save gagal
        public bool SimpanHasil()
        {
            // bounty/ekonomi kejaran dibuang: tidak ada yang disimpan/diambil
            Hasil = new MRHasilKejaran();
            GagalSimpan = false;
            return true;
        }

        public void BeriMasaAman(float detik) => logika.BeriMasaAman(detik);

        public void JedaSuara(bool jeda)
        {
            if (sirine != null) sirine.Stop();   // sirine tidak pernah dipanggil lagi
            sirineNyala = false;
        }

        void NyalakanSirine(bool nyala)
        {
            if (!MRGerbangC.Aktif) nyala = false;   // sirine polisi dibuang
            if (sirineNyala == nyala) return;
            sirineNyala = nyala;
            if (MRAudioKejaran.Sirine != null) { MRAudioKejaran.Sirine(nyala); return; }
            if (nyala)
            {
                if (sirine == null)
                {
                    sirine = gameObject.AddComponent<AudioSource>();
                    sirine.clip = MRAudioKejaran.SirineCadangan();
                    sirine.loop = true;
                    sirine.playOnAwake = false;
                    sirine.volume = 0.05f;
                }
                sirine.Play();
            }
            else if (sirine != null) sirine.Stop();
        }

        void BubarkanUnit()
        {
            foreach (var u in unit) if (u != null) u.Bubarkan();
            unit.Clear();
        }

        // Batal kontrak / keluar arena / menu: tanpa hadiah, tanpa denda, tidak ada yang tertinggal
        public void Batalkan() => Bersihkan();

        public void Bersihkan()
        {
            Aktif = false;
            NyalakanSirine(false);
            BubarkanUnit();
            logika.Reset();
            Roadblock.Reset();
            BonusRoadblock = 0;
            GagalSimpan = false;
            MRGerbangC.ResetSesi();
        }
    }
}
