// =============================================================================
//  Pengembangan 9: ghost (F5), cuaca (F10), damage part swap + eksperimen
//  deformasi (F9).
// =============================================================================
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        // ================= Ghost =================
        MRGhostData ghostData = new MRGhostData();
        readonly MRPerekamGhost perekam = new MRPerekamGhost();
        MRRekamanGhost ghostPutar;
        CarRig ghostRig;

        static string FolderGhost => Path.Combine(Application.persistentDataPath, "ghost");

        void SiapkanGhost(int arenaIdx)
        {
            perekam.Batal();
            if (!GameSave.Data.ghostAktif || System.Array.IndexOf(ghostData.arenaGhost, arenaIdx) < 0) return;
            perekam.Mulai(ghostData);
            ghostPutar = MRGhost.Muat(FolderGhost, kunciSesi, ghostData);
            if (!MRGhost.Valid(ghostPutar, arenaIdx, mobilSesi))
            {
                ghostPutar = null;
                hudMsg.text = "Belum ada ghost untuk mobil & mode ini";
                Invoke(nameof(ClearMsg), 2.4f);
                return;
            }
            var warna = new Color(0.2f, 0.9f, 1f, 0.28f);
            ghostRig = CarRig.Create("CarAI", warna, 0, isPlayer: false, modelKey: CarModelKeys[mobilSesi]);
            ghostRig.gameObject.name = "MR_Ghost";
            ghostRig.transform.SetParent(trackRoot.transform, false);
            ghostRig.transform.localScale = new Vector3(CarScale[mobilSesi, 0], CarScale[mobilSesi, 1], CarScale[mobilSesi, 2]);
            // tembus pandang dan tanpa collider: ghost tidak pernah menabrak
            foreach (var c in ghostRig.GetComponentsInChildren<Collider>()) Destroy(c);
            var m = Res.FxMat("MR_Ghost", warna);
            foreach (var r in ghostRig.GetComponentsInChildren<MeshRenderer>())
            {
                var ms = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < ms.Length; i++) ms[i] = m;
                r.sharedMaterials = ms;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            TaruhGhost(0f);
        }

        void TaruhGhost(float t)
        {
            bool ada = MRGhost.Pose(ghostPutar, t, out var s);
            ghostRig.gameObject.SetActive(ada);
            if (!ada) return;
            ghostRig.transform.position = new Vector3(s.x, s.y, s.z);
            ghostRig.transform.rotation = Quaternion.Euler(0f, s.yaw, 0f);
        }

        void UpdateGhost()
        {
            if (phase != RacePhase.Racing) return;
            perekam.Rekam(raceTime, player.Pos.x, player.Pos.y, player.Pos.z, player.HeadingDeg, player.Vel.magnitude);
            if (ghostRig != null && ghostPutar != null) TaruhGhost(raceTime);
        }

        bool SimpanGhost(float waktu)
        {
            var g = perekam.Selesai(kunciSesi, arenaSesi, mobilSesi, waktu);
            return g != null && MRGhost.Simpan(FolderGhost, g, ghostData);
        }

        void BersihkanGhost()
        {
            perekam.Batal();
            ghostPutar = null;
            if (ghostRig != null) Destroy(ghostRig.gameObject);
            ghostRig = null;
        }

        // ================= Cuaca =================
        MRKondisiCuaca cuacaSesi = MRKondisiCuaca.Cerah;
        float cuacaT, fpsRendah, fogAwal, fogAkhir;
        bool hujanDimatikan;
        Text hudCuaca;
        ParticleSystem hujan;

        float LajuAICuaca => Mathf.Sqrt(player.CuacaGrip);

        void BangunHudP9()
        {
            hudCuaca = Txt(hudRoot.transform, "", 26, new Color(0.75f, 0.9f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.945f), new Vector2(0.65f, 0.945f), new Vector2(0, -22), new Vector2(0, 22));
            hudSulit = Txt(hudRoot.transform, "", 28, Palette.Gold, TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.60f), new Vector2(0.65f, 0.60f), new Vector2(0, -24), new Vector2(0, 24));
            pausePanel.transform.SetAsLastSibling();
        }

        bool CuacaBerlakuDiSini => System.Array.IndexOf(MRCuacaDinamis.Data.arenaCuaca, builtArena) >= 0;

        void SiapkanCuacaP9()
        {
            // jelajah memakai arena 0 (distrik Kota) sebagai acuan pilihan cuaca
            cuacaSesi = MRCuacaDinamis.Pilih(GameSave.Data.modeCuaca, MRGerbangB.SedangJelajah ? 0 : arenaSesi, Random.Range(0, 1000));
            cuacaT = 0f; fpsRendah = 0f; hujanDimatikan = false;
            player.CuacaGrip = 1f;
            fogAwal = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear ? RenderSettings.fogStartDistance : 120f;
            fogAkhir = RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear ? RenderSettings.fogEndDistance : 900f;
            MatikanHujan();
            hudCuaca.text = "";
        }

        void UpdateCuacaP9(float dt)
        {
            if (screen != Screen.Balap || cuacaSesi == MRKondisiCuaca.Cerah || !CuacaBerlakuDiSini)
            {
                player.CuacaGrip = 1f;
                if (hudCuaca.text.Length > 0) hudCuaca.text = "";
                MatikanHujan();
                return;
            }
            var c = MRCuacaDinamis.Untuk(cuacaSesi);
            cuacaT = Mathf.Min(1f, cuacaT + dt / Mathf.Max(0.1f, MRCuacaDinamis.Data.transisiDetik));
            player.CuacaGrip = MRCuacaDinamis.GripTransisi(c.pengaliGrip, cuacaT);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = Mathf.Lerp(fogAwal, c.jarakPandangMeter * 0.15f, cuacaT);
            RenderSettings.fogEndDistance = Mathf.Lerp(fogAkhir, c.jarakPandangMeter, cuacaT);
            hudCuaca.text = $"CUACA: {MRCuacaDinamis.Nama(cuacaSesi).ToUpper()}  •  grip {player.CuacaGrip * 100f:0}%";

            // partikel: preset Rendah tanpa hujan; dimatikan bila FPS < 25 selama 5 detik
            fpsRendah = dt > 0.04f ? fpsRendah + dt : Mathf.Max(0f, fpsRendah - dt);
            hujanDimatikan |= fpsRendah > 5f;
            if (hujanDimatikan || cuacaSesi != MRKondisiCuaca.HujanRingan || !MRCuacaDinamis.PartikelBoleh(c, GameSave.Data.quality)) { MatikanHujan(); return; }
            if (hujan == null) hujan = BuatHujan();
            if (!hujan.gameObject.activeSelf) { hujan.gameObject.SetActive(true); hujan.Play(); }
            var main = hujan.main;
            main.maxParticles = GameSave.Data.quality >= 2 ? c.partikelMaks : c.partikelMaks / 2;
            var em = hujan.emission;
            em.rateOverTime = main.maxParticles * 1.4f;
            hujan.transform.position = cam.transform.position + cam.transform.forward * 12f + Vector3.up * 9f;
        }

        ParticleSystem BuatHujan()
        {
            var go = new GameObject("MR_Hujan");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true; main.startLifetime = 0.7f; main.startSpeed = 0f; main.startSize = 0.035f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(30f, 1f, 30f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = 0f; vel.y = -22f; vel.z = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.velocityScale = 0.04f; r.lengthScale = 2f;
            r.sharedMaterial = Res.FxMat("MR_Hujan", new Color(0.65f, 0.75f, 0.9f, 0.35f));
            ps.Play();
            return ps;
        }

        void MatikanHujan()
        {
            if (hujan != null && hujan.gameObject.activeSelf) hujan.gameObject.SetActive(false);
        }

        // ================= Damage lanjutan =================
        struct MeshDeform { public Mesh asli, klon; }
        readonly Dictionary<MeshFilter, MeshDeform> meshDeform = new Dictionary<MeshFilter, MeshDeform>();

        void TerapkanDamageLanjut(CarRig rig, MRTingkatDamage[] area, int car)
        {
            if (rig == null || area == null) return;
            var akar = MRPartRig.Akar(rig.transform, "DamageP9").transform;
            PartSwap(akar, rig, area, car);
            Deformasi(rig, area, car);
        }

        // panel bumper/kap/pintu varian "lepas" mengikuti tingkat damage tiap area
        void PartSwap(Transform akar, CarRig rig, MRTingkatDamage[] area, int car)
        {
            float w = rig.Bounds.size.x, h = rig.Bounds.size.y, l = rig.Bounds.size.z;
            var cat = MRPartRig.Bahan("PanelLepas", Palette.Paints[GameSave.Data.paintPerCar[car]].col, 0.7f, 0.6f);
            var gelap = MRPartRig.Bahan("Penyok", new Color(0.02f, 0.02f, 0.025f), 0.2f, 0.15f);
            for (int a = 0; a < 4; a++)
            {
                if (!MRDamageLanjut.PerluPartSwap(area[a])) continue;
                bool berat = area[a] == MRTingkatDamage.Berat;
                float miring = berat ? 16f : 7f;
                if (a == (int)MRAreaDamage.Depan || a == (int)MRAreaDamage.Belakang)
                {
                    float z = a == (int)MRAreaDamage.Depan ? 1f : -1f;
                    MRPartRig.Balok(akar, new Vector3(w * 0.08f, h * 0.2f, z * l * 0.51f), new Vector3(w * 0.8f, 0.16f, 0.1f), cat, new Vector3(0f, 0f, miring));
                    if (berat) MRPartRig.Balok(akar, new Vector3(0f, h * 0.66f, z * l * 0.33f), new Vector3(w * 0.66f, 0.04f, l * 0.2f), cat, new Vector3(-z * 22f, 0f, 3f));
                }
                else
                {
                    float x = a == (int)MRAreaDamage.Kanan ? 1f : -1f;
                    MRPartRig.Balok(akar, new Vector3(x * w * 0.52f, h * 0.36f, -l * 0.04f), new Vector3(0.05f, h * 0.3f, l * 0.3f), berat ? gelap : cat,
                        new Vector3(0f, x * (berat ? 9f : 4f), miring * 0.4f));
                }
            }
        }

        // EKSPERIMEN satu mobil: geser vertex tepi ke dalam. Mesh tidak readable = tetap part swap.
        void Deformasi(CarRig rig, MRTingkatDamage[] area, int car)
        {
            var d = MRCuacaDinamis.Data.damage;
            var mati = new List<MeshFilter>();
            foreach (var kv in meshDeform) if (kv.Key == null) mati.Add(kv.Key);
            foreach (var k in mati) { if (meshDeform[k].klon != null) Destroy(meshDeform[k].klon); meshDeform.Remove(k); }
            if (rig.ModelRoot == null || !d.deformasiAktif || car != d.eksperimenDeformasiMobilIndeks) return;

            var filter = rig.ModelRoot.GetComponentsInChildren<MeshFilter>();
            int total = 0;
            foreach (var f in filter)
            {
                var asal = meshDeform.TryGetValue(f, out var m) ? m.asli : f.sharedMesh;
                if (asal == null || !asal.isReadable) { Debug.Log("[MR_DEFORM] mesh tidak readable, hanya part swap"); return; }
                total += asal.vertexCount;
            }
            if (!MRDamageLanjut.BolehDeformasi(d, car, total)) return;

            bool utuh = true;
            foreach (var a in area) utuh &= a == MRTingkatDamage.Utuh;
            var mobil = rig.transform;
            float sw = rig.Bounds.size.x * 0.5f, sl = rig.Bounds.size.z * 0.5f;
            foreach (var f in filter)
            {
                if (!meshDeform.TryGetValue(f, out var md)) md = new MeshDeform { asli = f.sharedMesh };
                var asal = md.asli;
                if (md.klon != null) { Destroy(md.klon); md.klon = null; }
                f.sharedMesh = asal;
                meshDeform[f] = md;
                if (utuh) continue;
                var v = asal.vertices;
                for (int i = 0; i < v.Length; i++)
                {
                    var p = mobil.InverseTransformPoint(f.transform.TransformPoint(v[i]));
                    MRDamageLanjut.Geser(p.x, p.z, sw, sl, area, d.dalamPerTingkat, out float dx, out float dz);
                    if (dx == 0f && dz == 0f) continue;
                    p.x += dx; p.z += dz;
                    v[i] = f.transform.InverseTransformPoint(mobil.TransformPoint(p));
                }
                var baru = Instantiate(asal);
                baru.vertices = v;
                baru.RecalculateBounds();
                f.sharedMesh = baru;
                md.klon = baru;
                meshDeform[f] = md;
            }
        }
    }
}
