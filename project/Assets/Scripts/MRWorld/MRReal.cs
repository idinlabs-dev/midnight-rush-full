// =============================================================================
//  Midnight Rush - MRReal: dunia detail bertekstur foto untuk Kota Neon (arena 0)
//  dan Jalan Tol (arena 1). Menggantikan GLB low poly lama kedua arena itu.
//  Data : Resources/MRReal/{kota,tol}.bytes  (dibuat tools/real/buat_dunia.js)
//         Resources/MRReal/Tex/*            (tools/real/buat_tekstur.js)
//  Fisika, spline, AI, bengkel, dan traffic tidak berubah. Bila file hilang,
//  otomatis kembali ke dunia lama. Log: [MR_REAL]
// =============================================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MidnightRush.World
{
    public partial class MRWorld
    {
        class RealMat { public string name, tex, nrm; public float[] col, emis; public float rough, metal; public bool et, cut, wet, glow; }
        class RealMesh { public string mat; public Vector3[] v, n; public Vector2[] uv; public byte[] ao; public int[] t; }
        class RealInst { public int prefab; public Vector3 pos; public float yaw, scale; }
        class RealData
        {
            public string sky; public LightDef light;
            public RealMat[] mats; public RealMesh[][] prefabs; public RealMesh[] meshes; public RealInst[] inst;
        }

        static float[] Floats(BinaryReader r, int n) { var a = new float[n]; for (int i = 0; i < n; i++) a[i] = r.ReadSingle(); return a; }

        static RealMesh ReadMesh(BinaryReader r)
        {
            var m = new RealMesh { mat = r.ReadString() };
            int nv = r.ReadInt32();
            m.v = new Vector3[nv]; m.n = new Vector3[nv]; m.uv = new Vector2[nv]; m.ao = new byte[nv];
            for (int i = 0; i < nv; i++)
            {
                m.v[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
                m.n[i] = new Vector3(r.ReadSByte() / 127f, r.ReadSByte() / 127f, r.ReadSByte() / 127f);
                m.ao[i] = r.ReadByte();
                m.uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle());
            }
            m.t = new int[r.ReadInt32()];
            for (int i = 0; i < m.t.Length; i++) m.t[i] = r.ReadInt32();
            return m;
        }

        static RealData ReadReal(byte[] bytes)
        {
            using (var r = new BinaryReader(new MemoryStream(bytes)))
            {
                if (r.ReadInt32() != 0x3152524d) throw new InvalidDataException("[MR_REAL] format file salah");
                var d = new RealData { sky = r.ReadString() };
                d.light = new LightDef { sunDir = Floats(r, 3), sun = Floats(r, 3), ambSky = Floats(r, 3), ambGround = Floats(r, 3), fog = Floats(r, 3) };
                d.light.fogDensity = r.ReadSingle(); d.light.skyExp = r.ReadSingle(); d.light.skyRot = r.ReadSingle();
                d.light.night = r.ReadSingle(); d.light.emis = r.ReadSingle();
                d.mats = new RealMat[r.ReadInt32()];
                for (int i = 0; i < d.mats.Length; i++)
                {
                    var m = new RealMat { name = r.ReadString(), tex = r.ReadString(), nrm = r.ReadString() };
                    m.col = Floats(r, 3); m.emis = Floats(r, 3); m.rough = r.ReadSingle(); m.metal = r.ReadSingle();
                    m.et = r.ReadByte() != 0; m.cut = r.ReadByte() != 0; m.wet = r.ReadByte() != 0; m.glow = r.ReadByte() != 0;
                    d.mats[i] = m;
                }
                d.prefabs = new RealMesh[r.ReadInt32()][];
                for (int i = 0; i < d.prefabs.Length; i++)
                {
                    d.prefabs[i] = new RealMesh[r.ReadInt32()];
                    for (int j = 0; j < d.prefabs[i].Length; j++) d.prefabs[i][j] = ReadMesh(r);
                }
                d.meshes = new RealMesh[r.ReadInt32()];
                for (int i = 0; i < d.meshes.Length; i++) d.meshes[i] = ReadMesh(r);
                d.inst = new RealInst[r.ReadInt32()];
                for (int i = 0; i < d.inst.Length; i++)
                    d.inst[i] = new RealInst { prefab = r.ReadInt32(), pos = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), yaw = r.ReadSingle(), scale = r.ReadSingle() };
                return d;
            }
        }

        static Texture2D RealTex(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (name == "@banner_idin")
            {
                var banner = Res.Tex("banner_idin");
                if (banner == null) banner = Resources.Load<Texture2D>("banner_idin");
                return banner != null ? banner : Resources.Load<Texture2D>("MRReal/Tex/iklan0");
            }
            var t = Resources.Load<Texture2D>("MRReal/Tex/" + name);
            if (t == null) Debug.LogWarning("[MR_REAL] tekstur hilang: " + name);
            return t;
        }

        bool TryMakeReal(int arena)
        {
            if (arena != 0 && arena != 1) return false;
            var file = Resources.Load<TextAsset>("MRReal/" + (arena == 0 ? "kota" : "tol"));
            var shader = Resources.Load<Shader>("MRShaders/MRPbr");
            var glowShader = Resources.Load<Shader>("MRShaders/MRRealGlow");
            var skyShader = Resources.Load<Shader>("MRShaders/MRPano");
            if (file == null || shader == null || glowShader == null || skyShader == null)
            {
                Debug.LogWarning("[MR_REAL] aset tidak lengkap, memakai dunia lama");
                return false;
            }
            float t0 = Time.realtimeSinceStartup;
            RealData d;
            try { d = ReadReal(file.bytes); }
            catch (Exception e) { Debug.LogError("[MR_REAL] gagal membaca: " + e.Message); return false; }
            var skyTex = RealTex(d.sky);
            if (skyTex == null) return false;
            skyTex.wrapModeU = TextureWrapMode.Repeat;
            skyTex.wrapModeV = TextureWrapMode.Clamp;
            light = d.light;
            haze = Vector4.zero;
            sky = new Material(skyShader);

            foreach (var m in d.mats)
            {
                var mat = new Material(m.glow ? glowShader : shader) { name = m.name };
                var tex = RealTex(m.tex);
                if (tex != null) mat.SetTexture("_BaseMap", tex);
                var col = new Vector4(Mathf.Pow(m.col[0], 2.2f), Mathf.Pow(m.col[1], 2.2f), Mathf.Pow(m.col[2], 2.2f), 1f);
                mat.SetVector("_Col", col);
                if (!m.glow)
                {
                    var nrm = RealTex(m.nrm);
                    if (nrm != null) mat.SetTexture("_BumpMap", nrm);
                    mat.SetVector("_Emis", V(m.emis));
                    float strength = nrm == null ? 0f : m.wet ? 0.25f : 1f;
                    mat.SetVector("_Params", new Vector4(m.rough, m.metal, m.et ? 1f : 0f, strength));
                    mat.SetVector("_Flags", new Vector4(m.cut ? 1f : 0f, m.wet ? 1f : 0f, 0f, 0f));
                }
                materials[m.name] = mat;
            }
            ApplyGlobals(skyTex);

            // gabungkan per (sektor 150 m, material): draw call rendah, tetap bisa di-cull
            var batches = new Dictionary<string, Batch>();
            var keyMat = new Dictionary<string, string>();
            Action<RealMesh, Vector3, Quaternion, float, Vector3> append = (p, pos, rot, scale, anchor) =>
            {
                string key = Mathf.FloorToInt(anchor.x / 150f) + "," + Mathf.FloorToInt(anchor.z / 150f) + "|" + p.mat;
                Batch b;
                if (!batches.TryGetValue(key, out b)) { batches[key] = b = new Batch(); keyMat[key] = p.mat; }
                int start = b.v.Count;
                for (int i = 0; i < p.v.Length; i++)
                {
                    b.v.Add(pos + rot * (p.v[i] * scale));
                    b.n.Add(rot * p.n[i]);
                    b.uv.Add(p.uv[i]);
                    b.c.Add(new Color32(p.ao[i], p.ao[i], p.ao[i], 255));
                }
                for (int i = 0; i < p.t.Length; i++) b.t.Add(start + p.t[i]);
            };
            foreach (var p in d.meshes) if (p.v.Length > 0) append(p, Vector3.zero, Quaternion.identity, 1f, p.v[0]);
            foreach (var it in d.inst)
                foreach (var p in d.prefabs[it.prefab])
                    append(p, it.pos, Quaternion.Euler(0f, it.yaw * Mathf.Rad2Deg, 0f), it.scale, it.pos);
            foreach (var kv in batches)
            {
                var b = kv.Value;
                Spawn("real_" + kv.Key, keyMat[kv.Key], b.v.ToArray(), b.n.ToArray(), b.uv.ToArray(), b.c.ToArray(), b.t.ToArray());
            }
            gameObject.AddComponent<MidnightRush.Graphics.CarLights>();
            Debug.Log($"[MR_REAL] arena {arena} siap: {batches.Count} batch dalam {(Time.realtimeSinceStartup - t0):0.0} s");
            return true;
        }
    }
}
