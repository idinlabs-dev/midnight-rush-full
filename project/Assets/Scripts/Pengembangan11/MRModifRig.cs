// =============================================================================
//  Pengembangan 11: satu pintu wujud 3D konfigurasi modifikasi pada CarRig
//  (showroom, mobil pemain, thumbnail). Semua bentuk prosedural dari kotak
//  batas mobil + roda model. Posisi BELUM dikalibrasi di HP.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRModifRig
    {
        public const float NaikTurunMaks = 0.09f;   // meter pada slider +-1
        public const float CamberMaksDeg = 11f;

        public static void Terapkan(CarRig rig, MRKonfigModif k)
        {
            if (rig == null || k == null) return;
            MRVelgBan.Bersihkan(rig);   // bersihkan tempelan velg lama saja
            rig.AturStance(0f, 0f);
            // velg/bodykit/lampu/stiker dihapus total: tidak dipasang lagi
            // (patch Bukit menyisakan velg/cat/stiker; velg+stiker ditolak).
            float naik = k.tinggiSuspensi * NaikTurunMaks;
            rig.AturStance(naik, k.camber * CamberMaksDeg);

            SejajarkanBodi(rig, k);
        }

        // semua tempelan bodi ikut naik/turun (dipanggil ulang saat kerusakan digambar ulang)
        public static void SejajarkanBodi(CarRig rig, MRKonfigModif k)
        {
            if (rig == null || k == null) return;
            float naik = k.tinggiSuspensi * NaikTurunMaks;
            foreach (var nama in new[] { "PartE", "DamageE", "DamageP9", "StikerP10", "PartP11" })
            {
                var t = rig.transform.Find(nama);
                if (t != null) t.localPosition = new Vector3(0f, naik, 0f);
            }
        }

        static Mesh silinder;

        // silinder sepanjang sumbu X, diameter & panjang 1
        public static Transform Silinder(Transform induk, Vector3 pos, float diameter, float panjang, Material m, Vector3 rot = default)
        {
            if (silinder == null) silinder = Cincin(0f);
            return Bentuk(induk, silinder, pos, new Vector3(panjang, diameter, diameter), m, rot);
        }

        public static Transform Bentuk(Transform induk, Mesh mesh, Vector3 pos, Vector3 skala, Material m, Vector3 rot = default)
        {
            var go = new GameObject("Bentuk");
            go.layer = induk.gameObject.layer;
            go.transform.SetParent(induk, false);
            go.transform.localPosition = pos;
            go.transform.localScale = skala;
            go.transform.localRotation = Quaternion.Euler(rot);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        static readonly Dictionary<int, Mesh> cincin = new Dictionary<int, Mesh>();

        // cincin (atau cakram bila dalam=0) radius luar 0.5, tebal 1 di sumbu X
        public static Mesh Cincin(float dalam)
        {
            int kunci = Mathf.RoundToInt(dalam * 1000f);
            if (cincin.TryGetValue(kunci, out var ada) && ada != null) return ada;
            const int n = 24;
            var v = new List<Vector3>();
            var tri = new List<int>();
            float r0 = 0.5f * dalam, r1 = 0.5f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Vector3 A = new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)), B = new Vector3(0f, Mathf.Sin(b), Mathf.Cos(b));
                Vector3 x = new Vector3(0.5f, 0f, 0f);
                Quad(v, tri, A * r0 + x, A * r1 + x, B * r1 + x, B * r0 + x);   // muka +X
                Quad(v, tri, B * r0 - x, B * r1 - x, A * r1 - x, A * r0 - x);   // muka -X
                Quad(v, tri, A * r1 + x, A * r1 - x, B * r1 - x, B * r1 + x);   // luar
                if (dalam > 0f) Quad(v, tri, B * r0 + x, B * r0 - x, A * r0 - x, A * r0 + x);
            }
            var m = new Mesh { name = "Cincin" + kunci };
            m.SetVertices(v); m.SetTriangles(tri, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            cincin[kunci] = m;
            return m;
        }

        // dua sisi supaya arah pandang tidak pernah membuat muka hilang
        static void Quad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            for (int sisi = 0; sisi < 2; sisi++)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                if (sisi == 0) t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
                else t.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }
        }
    }
}
