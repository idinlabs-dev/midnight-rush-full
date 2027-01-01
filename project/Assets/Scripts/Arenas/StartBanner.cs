// =============================================================================
//  Midnight Rush - StartBanner.cs  (v0.3.0)
//  WAJIB: poster WEB DEVELOPER (banner_idin) di area start SEMUA arena.
//  - Mesh dibuat sendiri dengan UV eksplisit -> tidak terbalik / tidak tercermin.
//  - Menghadap grid pemain, di luar badan jalan, TANPA collider.
//  - Verifikasi + log [MR_ARENA] BANNER ... di setiap arena.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.Arenas
{
    public static class StartBanner
    {
        public const string TextureName = "banner_idin";
        static Texture _cached; // disimpan antar scene setelah sekali ketemu

        // Cari tekstur banner: Resources -> tekstur/sprite yang sudah dimuat -> material renderer di scene.
        public static Texture FindTexture(out string source)
        {
            source = "cache";
            if (_cached != null) return _cached;
            var t2 = Resources.Load<Texture2D>("Tex/" + TextureName) ?? Resources.Load<Texture2D>(TextureName);
            if (t2 != null) { source = "Resources/" + TextureName; return _cached = t2; }
            var spr = Resources.Load<Sprite>(TextureName);
            if (spr != null) { source = "Resources/" + TextureName + " (Sprite)"; return _cached = spr.texture; }
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
                if (t != null && t.name.ToLowerInvariant().Contains(TextureName)) { source = "loaded Texture2D '" + t.name + "'"; return _cached = t; }
            foreach (var s in Resources.FindObjectsOfTypeAll<Sprite>())
                if (s != null && s.name.ToLowerInvariant().Contains(TextureName)) { source = "loaded Sprite '" + s.name + "'"; return _cached = s.texture; }
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    var mt = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    if (mt != null && mt.name.ToLowerInvariant().Contains(TextureName)) { source = "material '" + m.name + "' di " + r.name; return _cached = mt; }
                }
            source = "TIDAK DITEMUKAN"; return null;
        }

        // Banner yang sudah ada di scene (Kota Senja lama) dan masih aktif?
        public static Renderer FindExistingActive()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.name.StartsWith("MR_Banner")) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    var mt = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : (m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null);
                    if (mt != null && mt.name.ToLowerInvariant().Contains(TextureName)) return r;
                }
            }
            return null;
        }

        /// <summary>
        /// Pasang banner. gridCenter = titik tengah grid; forward = arah balap di start; right = kanan trek.
        /// roadEdge = jarak tepi bahu dari tengah jalan. Banner diletakkan 'ahead' m di depan grid, di sisi kanan.
        /// </summary>
        public static GameObject Place(Transform parent, Vector3 gridCenter, Vector3 forward, Vector3 right, float roadEdge,
                                       float roadY, float ahead = 25f, float side = 1f, string suffix = "")
        {
            forward = new Vector3(forward.x, 0, forward.z).normalized; right = new Vector3(right.x, 0, right.z).normalized;
            var tex = FindTexture(out string src);

            float aspect = tex != null && tex.height > 0 ? tex.width / (float)tex.height : 2f;
            float h = 8f, w = h * aspect; if (w > 10f) { w = 10f; h = w / aspect; }
            float lateral = side * (roadEdge + 3f + w * 0.15f);
            Vector3 basePos = gridCenter + forward * ahead + right * lateral; basePos.y = roadY;

            var root = new GameObject("MR_Banner_WebDeveloper" + suffix);
            if (parent != null) root.transform.SetParent(parent, true);
            root.transform.position = basePos;
            // Wajah depan mesh = -Z lokal. Rotasi: +Z lokal = arah dari grid ke banner (menjauhi penonton),
            // dimiringkan 25° ke arah jalan supaya terbaca dari grid & dari jalur.
            Vector3 toBanner = basePos - gridCenter; toBanner.y = 0; toBanner.Normalize();
            Vector3 faceDir = Vector3.Slerp(forward, toBanner, 0.5f).normalized;
            root.transform.rotation = Quaternion.LookRotation(faceDir, Vector3.up);

            float bottom = 1.2f;
            // panel gambar
            var img = new GameObject("MR_BannerImage"); img.transform.SetParent(root.transform, false);
            img.AddComponent<MeshFilter>().sharedMesh = PosterMesh(w, h, bottom);
            var mr = img.AddComponent<MeshRenderer>(); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            Material mat;
            if (tex != null)
            {
                mat = new Material(MRUtil.Unlit) { name = "MR_BannerMat" };
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex); else mat.mainTexture = tex;
                MRUtil.SetColor(mat, "_BaseColor", new Color(0.92f, 0.92f, 0.92f, 1f)); // sedikit di bawah 1 -> tidak meledak, tetap terbaca
            }
            else mat = new Material(MRUtil.Unlit) { name = "MR_BannerMat_Fallback" };
            mr.sharedMaterial = mat;

            // rangka + tiang (tanpa collider)
            var frame = new MeshBuilder();
            frame.Box(new Vector3(0, bottom + h * 0.5f, 0.08f), new Vector3(w + 0.3f, h + 0.3f, 0.12f), Quaternion.identity);
            frame.Box(new Vector3(-w * 0.35f, bottom * 0.5f, 0.1f), new Vector3(0.22f, bottom, 0.22f), Quaternion.identity);
            frame.Box(new Vector3(w * 0.35f, bottom * 0.5f, 0.1f), new Vector3(0.22f, bottom, 0.22f), Quaternion.identity);
            var fgo = new GameObject("MR_BannerFrame"); fgo.transform.SetParent(root.transform, false);
            fgo.AddComponent<MeshFilter>().sharedMesh = frame.ToMesh("banner_frame");
            fgo.AddComponent<MeshRenderer>().sharedMaterial = MRUtil.NewLit("banner_darksteel", new Color(0.16f, 0.18f, 0.22f), 0.45f, 0.6f);

            if (tex == null)
            {
                // Fallback teks supaya tetap ada poster terbaca, + peringatan keras.
                var tgo = new GameObject("MR_BannerFallbackText"); tgo.transform.SetParent(root.transform, false);
                tgo.transform.localPosition = new Vector3(0, bottom + h * 0.5f, -0.02f);
                tgo.transform.localRotation = Quaternion.identity; // TextMesh terbaca dari -Z (sama dengan wajah poster)
                var tm = tgo.AddComponent<TextMesh>(); tm.text = "WEB DEVELOPER"; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
                tm.characterSize = 0.12f; tm.fontSize = 64; tm.color = Color.white; tm.fontStyle = FontStyle.Bold;
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); if (font != null) { tm.font = font; tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
                MRUtil.SetColor(mat, "_BaseColor", new Color(0.12f, 0.14f, 0.18f));
            }

            Verify(root, gridCenter, forward, right, roadEdge, src, tex != null);
            return root;
        }

        // Quad dengan wajah -Z, u kiri->kanan sesuai sudut pandang penonton di -Z, v bawah->atas.
        static Mesh PosterMesh(float w, float h, float bottom)
        {
            var m = new Mesh { name = "banner_quad" };
            m.vertices = new[] { new Vector3(-w / 2, bottom, 0), new Vector3(-w / 2, bottom + h, 0), new Vector3(w / 2, bottom + h, 0), new Vector3(w / 2, bottom, 0) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            m.RecalculateBounds(); return m;
        }

        static void Verify(GameObject root, Vector3 gridCenter, Vector3 forward, Vector3 right, float roadEdge, string src, bool hasTex)
        {
            Vector3 face = -root.transform.forward;             // normal wajah poster
            Vector3 toGrid = gridCenter - root.transform.position; toGrid.y = 0; toGrid.Normalize();
            float facing = Vector3.Dot(face, toGrid);
            float lateral = Mathf.Abs(Vector3.Dot(root.transform.position - gridCenter, right));
            int cols = root.GetComponentsInChildren<Collider>(true).Length;
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            // tegak: sumbu atas banner ke atas; tidak tercermin: +X banner = kanan penonton di grid
            float tegak = Vector3.Dot(root.transform.up, Vector3.up);
            float searah = Vector3.Dot(root.transform.right, Vector3.Cross(Vector3.up, -face));
            bool ok = facing > 0.5f && tegak > 0.99f && searah > 0.99f && root.transform.lossyScale.x > 0f
                && lateral > roadEdge + 1f && hasTex;
            string msg = $"[MR_ARENA] BANNER {(ok ? "OK" : "PERIKSA")} '{root.name}' facing={facing:0.00} (>0.5 menghadap grid) tegak={tegak:0.00} searah={searah:0.00} jarakSamping={lateral:0.0} m (tepi jalan {roadEdge:0.0}) collider={cols}->0 tekstur={src}";
            if (ok) Debug.Log(msg); else Debug.LogWarning(msg.Replace("[MR_ARENA]", "[MR_ARENA][WARN]"));
            if (!hasTex) Debug.LogWarning("[MR_ARENA][WARN] banner_idin tidak ditemukan! Taruh file gambar di Assets/Resources/banner_idin.png (Texture Type: Default atau Sprite). Sementara dipasang poster teks 'WEB DEVELOPER'.");
        }
    }
}
