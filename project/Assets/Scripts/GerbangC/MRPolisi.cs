// =============================================================================
//  Gerbang C (C3): satu unit polisi Heat 1 di dunia game. Reuse CarRig +
//  lampu atap merah/biru berkedip bergantian (material Fx yang sudah ada,
//  tanpa shader baru). Gerak ada di MRPolisiGerak (murni, teruji headless).
//
//  AUDIO: MRAudioPack ada di project utama (tidak ikut zip). Sambungkan lewat
//  MRAudioKejaran sekali saat start, mis. MRAudioKejaran.Sirine = nyala => ...
//  Bila Sirine tidak disambungkan, dipakai nada dua-tone prosedural sederhana
//  supaya kejaran tetap berbunyi.
// =============================================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRAudioKejaran
    {
        public static Action<bool> Sirine;      // true = mulai, false = berhenti
        public static Action Terdeteksi, Lolos, Tertangkap;

        static AudioClip cadangan;

        public static AudioClip SirineCadangan()
        {
            if (cadangan != null) return cadangan;
            const int rate = 22050;
            var data = new float[rate];          // 1 detik, loop: 0,5 dtk 660 Hz + 0,5 dtk 880 Hz
            float fase = 0f;
            for (int i = 0; i < rate; i++)
            {
                float f = i < rate / 2 ? 660f : 880f;
                fase += f / rate;
                data[i] = Mathf.Sin(fase * 2f * Mathf.PI) * 0.6f;
            }
            cadangan = AudioClip.Create("SirineCadangan", rate, 1, rate, false);
            cadangan.SetData(data, 0);
            return cadangan;
        }
    }

    public class MRPolisi : MonoBehaviour
    {
        public CarRig Rig { get; private set; }
        public MRUnitPolisi Unit { get; private set; }
        public float S => Unit.S;
        public float Lat => Unit.Lat;
        public float Speed => Unit.Speed;

        Spline spline;
        MRHeatData data;
        Renderer merah, biru;
        static readonly Dictionary<string, Material> bahan = new Dictionary<string, Material>();

        public static MRPolisi Bangun(Transform induk, Spline spline, float sPemain, int arahPemain, int nomor, MRHeatData data,
                                      MRPeranPolisi peran = MRPeranPolisi.Pengejar)
        {
            if (!MRGerbangC.Aktif) return null;   // polisi tidak boleh spawn di mode apa pun
            var go = new GameObject("MR_Polisi_" + nomor);
            go.transform.SetParent(induk, false);
            var p = go.AddComponent<MRPolisi>();
            p.spline = spline;
            p.data = data;
            p.Unit = peran == MRPeranPolisi.Interceptor
                ? MRPolisiKoordinasi.SpawnInterceptor(nomor, sPemain, arahPemain, spline.Length)
                : MRPolisiGerak.Spawn(nomor, sPemain, arahPemain, spline.Length, data);

            p.Rig = CarRig.Create("CarAI", peran == MRPeranPolisi.Interceptor ? new Color(0.04f, 0.05f, 0.09f) : new Color(0.92f, 0.93f, 0.95f), 0, isPlayer: false, modelKey: "stuttgart_gt3rs");   // sport lama dibuang; polisi pakai GT3 RS final
            p.Rig.gameObject.name = "MobilPolisi_" + nomor;
            p.Rig.transform.SetParent(go.transform, true);   // ikut disembunyikan/dihapus bersama unit
            try { CarContactShadow.Attach(p.Rig.gameObject, 0.82f); }
            catch (Exception e) { Debug.LogWarning("[MR_POLISI] ContactShadow skip: " + e.Message); }
            float tinggi = Mathf.Clamp(p.Rig.Bounds.size.y, 1.1f, 1.8f);
            p.merah = p.Lampu("LampuMerah", new Vector3(-0.34f, tinggi + 0.08f, -0.15f), new Color(1f, 0.08f, 0.1f));
            p.biru = p.Lampu("LampuBiru", new Vector3(0.34f, tinggi + 0.08f, -0.15f), new Color(0.1f, 0.35f, 1f));
            p.Pasang(0f);
            return p;
        }

        Renderer Lampu(string nama, Vector3 pos, Color warna)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = nama;
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            g.transform.SetParent(Rig.transform, false);
            g.transform.localPosition = pos;
            g.transform.localScale = new Vector3(0.5f, 0.16f, 0.3f);
            var r = g.GetComponent<MeshRenderer>();
            if (!bahan.TryGetValue(nama, out var m) || m == null) bahan[nama] = m = Res.FxMat(nama, warna);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        public void Tick(float dt, MRKonteksKejar konteks, IList<Vector2> hambatan)
        {
            MRPolisiGerak.Tick(Unit, dt, konteks, data, hambatan);
            Pasang(dt);
        }

        void Pasang(float dt)
        {
            spline.SampleAt(Unit.S, out var p, out var t, out _);
            Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
            Vector3 maju = t * Unit.Arah;
            Rig.transform.position = p + r * Unit.Lat;
            Rig.transform.rotation = Quaternion.Euler(0f, Mathf.Atan2(maju.x, maju.z) * Mathf.Rad2Deg, 0f);
            if (dt > 0f) Rig.Animate(Unit.Speed, 0f, false, false, dt, Time.time, maju * Unit.Speed);
            bool fase = Mathf.Repeat(Time.time * 3f + Unit.Nomor * 0.5f, 1f) < 0.5f;
            merah.enabled = fase;
            biru.enabled = !fase;
        }

        public void Bubarkan()
        {
            Rig = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
