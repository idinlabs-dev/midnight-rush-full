// =============================================================================
//  Gerbang E (E1): distrik Perkampungan — jalan kecil, rumah, warung, tikungan
//  sempit. Geometri prosedural digabung per material (draw call sedikit).
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush
{
    public static class MRDuniaKampung
    {
        public const float SetengahJalan = 4.5f;

        public static Vector3[] TitikKontrol()
        {
            float[,] p = { {0,0}, {0,90}, {25,150}, {85,165}, {110,220}, {180,235}, {235,190}, {200,135},
                           {240,80}, {300,60}, {295,-15}, {230,-40}, {170,-15}, {120,-70}, {45,-85} };
            var v = new Vector3[p.GetLength(0)];
            for (int i = 0; i < v.Length; i++) v[i] = new Vector3(p[i, 0], 0f, p[i, 1]);
            return v;
        }

        class Jaring
        {
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<int> t = new List<int>();

            public void Segi4(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }

            public void Kotak(Vector3 pusat, Vector3 ukuran, float yaw)
            {
                var q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 x = q * Vector3.right * ukuran.x * 0.5f, y = Vector3.up * ukuran.y * 0.5f, z = q * Vector3.forward * ukuran.z * 0.5f;
                Segi4(pusat - x - y - z, pusat - x + y - z, pusat + x + y - z, pusat + x - y - z);
                Segi4(pusat + x - y + z, pusat + x + y + z, pusat - x + y + z, pusat - x - y + z);
                Segi4(pusat - x - y + z, pusat - x + y + z, pusat - x + y - z, pusat - x - y - z);
                Segi4(pusat + x - y - z, pusat + x + y - z, pusat + x + y + z, pusat + x - y + z);
                Segi4(pusat - x + y - z, pusat - x + y + z, pusat + x + y + z, pusat + x + y - z);
            }

            // atap pelana
            public void Atap(Vector3 dasar, float lebar, float panjang, float tinggi, float yaw)
            {
                var q = Quaternion.Euler(0f, yaw, 0f);
                Vector3 x = q * Vector3.right * lebar * 0.5f, z = q * Vector3.forward * panjang * 0.5f, y = Vector3.up * tinggi;
                Segi4(dasar - x - z, dasar - x + z, dasar + y + z, dasar + y - z);
                Segi4(dasar + y - z, dasar + y + z, dasar + x + z, dasar + x - z);
                Segi4(dasar - x - z, dasar + y - z, dasar + x - z, dasar + x - z);
                Segi4(dasar + x + z, dasar + y + z, dasar - x + z, dasar - x + z);
            }

            public void Pasang(Transform induk, string nama, Color warna, float halus = 0.15f)
            {
                if (v.Count == 0) return;
                var mesh = new Mesh { name = nama, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(v);
                mesh.SetTriangles(t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                var go = new GameObject(nama);
                go.transform.SetParent(induk, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                var m = MRPartRig.Bahan(nama, warna, 0f, halus, "MRSurface");
                if (nama == "Kampung_Jendela") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", warna * 1.4f); }
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        public static Spline Bangun(GameObject akar)
        {
            var spline = new Spline(TitikKontrol(), 48);
            var induk = akar.transform;
            // dekor sudah lengkap: cegah DayLookFix menambah dekor kota di atas rumah
            new GameObject("MR_NeonDecor").transform.SetParent(induk, false);
            var tanah = new Jaring(); var jalan = new Jaring(); var marka = new Jaring();
            var bata = new Jaring(); var krem = new Jaring(); var hijau = new Jaring();
            var genteng = new Jaring(); var warung = new Jaring(); var batang = new Jaring();
            var daun = new Jaring(); var lampu = new Jaring();

            tanah.Kotak(new Vector3(115f, -0.6f, 75f), new Vector3(620f, 1f, 560f), 0f);

            int n = spline.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 a = spline.Pts[i], b = spline.Pts[j];
                Vector3 ra = spline.Right(i) * SetengahJalan, rb = spline.Right(j) * SetengahJalan;
                var up = Vector3.up * 0.03f;
                jalan.Segi4(a - ra + up, b - rb + up, b + rb + up, a + ra + up);
                if (i % 4 < 2)
                {
                    var ma = spline.Right(i) * 0.09f; var mb = spline.Right(j) * 0.09f;
                    marka.Segi4(a - ma + up * 2, b - mb + up * 2, b + mb + up * 2, a + ma + up * 2);
                }
            }

            // bengkel dipasang otomatis di ruas paling lurus: beri ruang kosong
            float sBengkel = MRBengkelLogika.PilihTitik(spline.Length,
                s => { spline.SampleAt(s, out _, out _, out float k); return k; });
            var rng = new System.Random(8);
            int nomor = 0;
            for (float s = 6f; s < spline.Length; s += 11f)
                for (int sisi = -1; sisi <= 1; sisi += 2)
                {
                    nomor++;
                    if (sisi > 0 && Mathf.Abs(MRPolisiGerak.Selisih(s, sBengkel, spline.Length)) < 28f) continue;
                    spline.SampleAt(s, out var p, out var t, out _);
                    var r = Vector3.Cross(Vector3.up, t).normalized * sisi;
                    float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg;
                    float dalam = 5f + (float)rng.NextDouble() * 2f, tinggi = 2.6f + (float)rng.NextDouble() * 1.4f;
                    var pos = p + r * (SetengahJalan + 4.2f + dalam * 0.5f);
                    if (!Lapang(spline, pos, SetengahJalan + 4f)) continue;
                    if (nomor % 7 == 0)   // warung: meja, tiang, atap terpal
                    {
                        warung.Kotak(pos + Vector3.up * 0.55f, new Vector3(2.4f, 1.1f, 4f), yaw);
                        warung.Kotak(pos + Vector3.up * 2.45f, new Vector3(3.8f, 0.14f, 5f), yaw);
                        batang.Kotak(pos - r * 1.6f + t * 2.2f + Vector3.up * 1.2f, new Vector3(0.14f, 2.4f, 0.14f), yaw);
                        batang.Kotak(pos - r * 1.6f - t * 2.2f + Vector3.up * 1.2f, new Vector3(0.14f, 2.4f, 0.14f), yaw);
                        continue;
                    }
                    var dinding = nomor % 3 == 0 ? bata : nomor % 3 == 1 ? krem : hijau;
                    dinding.Kotak(pos + Vector3.up * tinggi * 0.5f, new Vector3(dalam, tinggi, 7f), yaw);
                    genteng.Atap(pos + Vector3.up * tinggi, dalam + 0.9f, 7.8f, 1.6f, yaw);
                    lampu.Kotak(pos - r * (dalam * 0.5f + 0.02f) + Vector3.up * 1.4f + t * 1.6f, new Vector3(0.06f, 0.8f, 1.1f), yaw);
                    var pohon = p + r * (SetengahJalan + 2.6f) + t * 5.5f;
                    if (nomor % 4 == 0 && Lapang(spline, pohon, SetengahJalan + 2f))
                    {
                        batang.Kotak(pohon + Vector3.up, new Vector3(0.25f, 2f, 0.25f), yaw);
                        daun.Kotak(pohon + Vector3.up * 2.6f, new Vector3(1.8f, 1.5f, 1.8f), yaw + 45f);
                    }
                }

            tanah.Pasang(induk, "Kampung_Tanah", new Color(0.09f, 0.12f, 0.08f));
            jalan.Pasang(induk, "Kampung_Jalan", new Color(0.07f, 0.075f, 0.085f), 0.45f);
            marka.Pasang(induk, "Kampung_Marka", new Color(0.85f, 0.82f, 0.6f));
            bata.Pasang(induk, "Kampung_Bata", new Color(0.55f, 0.22f, 0.16f));
            krem.Pasang(induk, "Kampung_Krem", new Color(0.72f, 0.65f, 0.48f));
            hijau.Pasang(induk, "Kampung_Hijau", new Color(0.2f, 0.45f, 0.38f));
            genteng.Pasang(induk, "Kampung_Genteng", new Color(0.36f, 0.13f, 0.08f), 0.3f);
            warung.Pasang(induk, "Kampung_Warung", new Color(0.1f, 0.35f, 0.75f));
            batang.Pasang(induk, "Kampung_Kayu", new Color(0.28f, 0.18f, 0.1f));
            daun.Pasang(induk, "Kampung_Daun", new Color(0.07f, 0.32f, 0.12f));
            lampu.Pasang(induk, "Kampung_Jendela", new Color(1f, 0.82f, 0.4f), 0.6f);
            return spline;
        }

        // cukup jauh dari SEMUA ruas jalan (bukan hanya ruas asalnya)
        static bool Lapang(Spline s, Vector3 p, float min)
        {
            for (int i = 0; i < s.Count; i++)
            {
                float dx = s.Pts[i].x - p.x, dz = s.Pts[i].z - p.z;
                if (dx * dx + dz * dz < min * min) return false;
            }
            return true;
        }
    }
}
