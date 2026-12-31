// =============================================================================
//  Pengembangan 9 (F3/F6/F7/F8): sambungan ke kejaran yang sudah ada.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        readonly MRPursuitBreaker breaker = new MRPursuitBreaker();
        readonly List<Transform> objekBreaker = new List<Transform>();
        readonly float[] polisiTerhambat = new float[8];
        GameObject akarBreaker;
        readonly Dictionary<int, bool[]> breakerTerpakai = new Dictionary<int, bool[]>();   // per dunia, per kejaran
        bool kejaranDicatat = true;
        Text hudSulit;

        // dipanggil MulaiKontrak setelah kontrak diterima
        void SiapkanKontrakP9()
        {
            kejaranDicatat = false;
            breakerTerpakai.Clear();
            var d = MRHeatPerMobil.Data;
            float s = spline.CumLen[playerIdx];
            float heat = MRHeatPerMobil.Heat(GameSave.Data.carIndex);
            kontrak.Logika.Data.radiusDeteksi *= MRHeatPerMobil.PengaliDeteksi(heat, d);
            int awal = Mathf.Min(MRHeatPerMobil.HeatAwalMinimum(heat), MRKarierLanjut.HeatTerbuka());
            if (awal > 1) kontrak.HeatMinimal(awal, s, arahPemain);
            if (sulitAktif != null)
            {
                tokenSulit = MREndgame.MulaiKontrakSulit(sulitAktif);
                kontrak.Data.durasiTargetDetik = sulitAktif.Target;
                kontrak.Data.nama = sulitAktif.nama.ToUpper();
                kontrak.HeatMinimal(sulitAktif.HeatMulai, s, arahPemain);
                int perlu = sulitAktif.roadblock;
                if (perlu > 0) kontrak.SyaratTambahan = () => kontrak.RoadblockLewat >= perlu;
            }
            BangunBreaker(d);
        }

        void BangunBreaker(MRHeatPerMobilData d)
        {
            BersihkanBreaker();
            breaker.Siapkan(spline.Length, d.pursuitBreakerPerArena);
            for (int i = 0; i < polisiTerhambat.Length; i++) polisiTerhambat[i] = 0f;
            // pindah distrik bolak-balik tidak mengisi ulang breaker yang sudah dipakai
            if (breakerTerpakai.TryGetValue(builtArena, out var lama) && lama.Length == breaker.Terpakai.Length) breaker.Terpakai = lama;
            else breakerTerpakai[builtArena] = breaker.Terpakai;
            akarBreaker = new GameObject("MR_PursuitBreaker");
            akarBreaker.transform.SetParent(trackRoot.transform, false);
            var tiang = MRPartRig.Bahan("BreakerTiang", new Color(0.35f, 0.24f, 0.12f), 0.2f, 0.3f);
            var drum = MRPartRig.Bahan("BreakerDrum", new Color(0.8f, 0.35f, 0.05f), 0.6f, 0.45f);
            var tanda = Res.FxMat("MR_Breaker", new Color(1f, 0.55f, 0.05f, 0.7f));
            for (int i = 0; i < breaker.S.Length; i++)
            {
                spline.SampleAt(breaker.S[i], out var p, out var t, out _);
                var go = new GameObject("Breaker" + i).transform;
                go.SetParent(akarBreaker.transform, false);
                go.position = p;
                go.rotation = Quaternion.Euler(0f, Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg, 0f);
                float x = breaker.Sisi[i] * (roadHalf - 0.6f);
                MRPartRig.Balok(go, new Vector3(x, 2f, 0f), new Vector3(0.3f, 4f, 0.3f), tiang);
                for (int k = 0; k < 6; k++)
                    MRPartRig.Balok(go, new Vector3(x + (k % 3 - 1) * 0.55f, 4.3f + (k / 3) * 0.75f, 0f), new Vector3(0.5f, 0.7f, 0.5f), drum);
                MRPartRig.Balok(go, new Vector3(x, 0.06f, 0f), new Vector3(2.2f, 0.04f, 2.2f), tanda);
                MRPartRig.Tulisan(go, "BREAKER", new Vector3(x, 6.3f, 0f), 0f, 0.12f, Palette.Gold);
                if (breaker.Terpakai[i]) go.localRotation *= Quaternion.Euler(0f, 0f, breaker.Sisi[i] * 70f);
                objekBreaker.Add(go);
            }
        }

        void BersihkanBreaker()
        {
            if (akarBreaker != null) Destroy(akarBreaker);
            akarBreaker = null;
            objekBreaker.Clear();
            if (hudSulit != null) hudSulit.text = "";
        }

        // dipanggil UpdateJelajah setelah UpdateKejaran
        void UpdatePolisiP9(float dt)
        {
            if (!kontrak.Aktif) { if (akarBreaker != null) BersihkanBreaker(); return; }
            if (akarBreaker == null) BangunBreaker(MRHeatPerMobil.Data);   // pindah distrik
            float s = spline.CumLen[playerIdx];
            int kena = kontrak.Logika.Status == MRStatusKejaran.Dikejar
                ? breaker.Cek(s, spline.Lateral(player.Pos, playerIdx), player.Vel.magnitude, spline.Length, roadLimit) : -1;
            if (kena >= 0)
            {
                var d = MRHeatPerMobil.Data;
                if (kena < objekBreaker.Count) objekBreaker[kena].localRotation *= Quaternion.Euler(0f, 0f, breaker.Sisi[kena] * 70f);
                for (int i = 0; i < kontrak.Unit.Count && i < polisiTerhambat.Length; i++)
                {
                    var u = kontrak.Unit[i];
                    if (u != null && MRPursuitBreaker.KenaPolisi(u.S, u.Unit.Arah, breaker.S[kena], spline.Length))
                        polisiTerhambat[i] = d.jedaPolisiDetik;
                }
                kontrak.TambahBonus(d.bountyBreaker);
                fxSrc.PlayOneShot(clipCrash, 0.8f); shake = 0.3f;
                hudMsg.text = $"PURSUIT BREAKER! +{d.bountyBreaker} bounty";
                Invoke(nameof(ClearMsg), 2f);
            }
            for (int i = 0; i < kontrak.Unit.Count && i < polisiTerhambat.Length; i++)
            {
                if (polisiTerhambat[i] <= 0f || kontrak.Unit[i] == null) continue;
                polisiTerhambat[i] -= dt;
                kontrak.Unit[i].Unit.Speed = 0f;
            }
            if (sulitAktif != null && sulitAktif.roadblock > 0)
                hudSulit.text = $"Roadblock {Mathf.Min(kontrak.RoadblockLewat, sulitAktif.roadblock)}/{sulitAktif.roadblock}";
        }

        // teks tambahan untuk layar hasil kejaran; efek ke save hanya sekali per kontrak
        string CatatHasilKejaranP9(bool lolos)
        {
            if (kejaranDicatat) return "";
            kejaranDicatat = true;
            BersihkanBreaker();
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            string s = "";
            if (lolos)
            {
                MRHeatPerMobil.CatatLolos(car, kontrak.Eskalasi.Heat);
                MRHeatPerMobil.SesiSelesai(car);
            }
            else if (MRHeatPerMobil.CatatTertangkap(car)) s += $"\n{CarNames[car]} DITAHAN. Tebus atau pakai mobil lain.";
            else if (GameSave.Data.impoundStrike[car] > 0) s += $"\nStrike impound {GameSave.Data.impoundStrike[car]}/{MRHeatPerMobil.Data.strikeUntukImpound}";
            s += $"\nHeat tersimpan mobil ini: {MRHeatPerMobil.Heat(car):0.0}";
            if (sulitAktif != null)
            {
                if (!MREndgame.SelesaikanKontrakSulit(tokenSulit, lolos, kontrak.DurasiDikejar, kontrak.RoadblockLewat, out var h))
                    s += "\nBonus kontrak sulit gagal disimpan.";
                else if (h.berhasil) s += $"\nKONTRAK SULIT: +{Koin(h.koin)} koin  |  +{Koin(h.bounty)} bounty";
                else s += "\nKontrak sulit gagal: " + h.alasan;
                hasilBody.fontSize = 30;
            }
            RefreshCoins();
            return s;
        }
    }
}
