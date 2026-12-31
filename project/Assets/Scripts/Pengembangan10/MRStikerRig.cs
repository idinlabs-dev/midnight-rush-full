// =============================================================================
//  Pengembangan 10 (G1): wujud 3D stiker pada CarRig — dua sisi mobil.
//  Dipanggil untuk showroom, mobil pemain, dan thumbnail (lintasan yang sama,
//  §11). Rival/bos tidak pernah dipanggil, identitas mereka tetap.
//  Posisi memakai kotak Bounds mobil (seperti MRPartRig), belum dicek di HP.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRStikerRig
    {
        static readonly Dictionary<string, Mesh> mesh = new Dictionary<string, Mesh>();

        static Mesh Bentuk(string id)
        {
            if (mesh.TryGetValue(id, out var m) && m != null) return m;
            var p = MRBentukStiker.Poligon(id);
            var t = MRBentukStiker.Segitiga(p);
            int n = p.Length;
            var v = new Vector3[n * 2];
            var nor = new Vector3[n * 2];
            for (int i = 0; i < n; i++)
            {
                v[i] = v[i + n] = new Vector3(p[i].x, p[i].y, 0f);
                nor[i] = Vector3.back; nor[i + n] = Vector3.forward;
            }
            var tri = new int[t.Length * 2];
            for (int i = 0; i < t.Length; i += 3)
            {
                tri[i] = t[i]; tri[i + 1] = t[i + 2]; tri[i + 2] = t[i + 1];          // muka
                int j = t.Length + i;
                tri[j] = t[i] + n; tri[j + 1] = t[i + 1] + n; tri[j + 2] = t[i + 2] + n;  // belakang
            }
            m = new Mesh { name = "Stiker_" + id, vertices = v, normals = nor, triangles = tri };
            m.RecalculateBounds();
            mesh[id] = m;
            return m;
        }

        public static void Terapkan(CarRig rig, int car)
        {
            if (rig == null) return;
            var semua = GameSave.Data.stikerPerCar;
            if (semua == null || car < 0 || car >= semua.Length) return;
            var akar = MRPartRig.Akar(rig.transform, "StikerP10").transform;
            var isi = semua[car].isi;
            float w = rig.Bounds.size.x, h = rig.Bounds.size.y, l = rig.Bounds.size.z;
            int nomor = GameSave.Data.visualPerCar[car].nomorBalap;
            for (int i = 0; i < isi.Length; i++)
            {
                var s = isi[i];
                var warna = Palette.Paints[s.warnaAksen].col;
                var bahan = MRPartRig.Bahan("Stiker", warna, 0.1f, 0.5f);
                // tiap lapis sedikit lebih keluar supaya tidak z-fighting (urut lapisan)
                float tebal = 0.012f + s.lapisan * 0.0015f + i * 0.0001f;
                var panel = (MRPanelStiker)s.panel;
                var rz = Quaternion.Euler(0f, 0f, -s.rotasi);
                for (int sisi = -1; sisi <= 1; sisi += 2)
                {
                    bool pintu = panel == MRPanelStiker.DuaPintu || panel == MRPanelStiker.PintuKiri || panel == MRPanelStiker.PintuKanan;
                    if (panel == MRPanelStiker.PintuKiri && sisi > 0) continue;
                    if (panel == MRPanelStiker.PintuKanan && sisi < 0) continue;
                    if (!pintu && sisi > 0) continue;   // panel tunggal: sekali saja

                    Vector3 pos, normal;
                    Quaternion rot;
                    if (pintu)
                    {
                        pos = new Vector3(sisi * w * 0.5f, h * (0.2f + 0.5f * s.y), s.x * l * 0.36f);
                        normal = Vector3.right * sisi;
                        // sumbu X lokal mengikuti panjang mobil; sisi kanan & kiri saling cermin
                        rot = Quaternion.Euler(0f, -sisi * 90f, 0f) * rz;
                    }
                    else if (panel == MRPanelStiker.Kap || panel == MRPanelStiker.Atap)
                    {
                        bool kap = panel == MRPanelStiker.Kap;
                        pos = new Vector3((s.y - 0.5f) * w * 0.5f, h * (kap ? 0.64f : 1f), l * (kap ? 0.28f + s.x * 0.1f : -0.05f + s.x * 0.14f));
                        normal = Vector3.up;
                        rot = Quaternion.Euler(90f, 0f, 0f) * rz;
                    }
                    else
                    {
                        float arah = panel == MRPanelStiker.BumperDepan ? 1f : -1f;
                        pos = new Vector3(s.x * w * 0.35f, h * (0.14f + 0.28f * s.y), arah * l * 0.5f);
                        normal = Vector3.forward * arah;
                        rot = Quaternion.Euler(0f, arah > 0f ? 180f : 0f, 0f) * rz;
                    }
                    pos += normal * tebal;

                    var go = new GameObject("Stiker" + i);
                    go.layer = akar.gameObject.layer;
                    go.transform.SetParent(akar, false);
                    go.transform.localPosition = pos;
                    go.transform.localRotation = rot;
                    go.transform.localScale = Vector3.one * (0.5f * s.skala);
                    go.AddComponent<MeshFilter>().sharedMesh = Bentuk(s.idBentuk);
                    go.AddComponent<MeshRenderer>().sharedMaterial = bahan;
                    if (s.idBentuk == "angka_balap")
                    {
                        float terang = warna.r * 0.3f + warna.g * 0.6f + warna.b * 0.1f;
                        var teks = MRPartRig.Tulisan(akar, (nomor > 0 ? nomor : 7).ToString(), pos + normal * 0.008f,
                            0f, 0.04f * s.skala, terang > 0.5f ? Color.black : Color.white);
                        teks.transform.localRotation = rot;
                    }
                }
            }
        }
    }
}
