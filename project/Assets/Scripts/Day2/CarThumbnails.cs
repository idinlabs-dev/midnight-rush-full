// Midnight Rush Day 2 - thumbnail kartu Pilih Mobil difoto langsung dari model 3D-nya,
// jadi tiap mobil unik dan warnanya selalu sama dengan mobil di showroom.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MidnightRush
{
    public class CarThumbnails : MonoBehaviour
    {
        const int Layer = 30, W = 384, H = 272;
        static readonly Vector3 Booth = new Vector3(0f, -3000f, 0f);

        readonly RawImage[] targets = new RawImage[Bootstrap.CarNames.Length];
        readonly string[] shown = new string[Bootstrap.CarNames.Length];
        readonly string[] wanted = new string[Bootstrap.CarNames.Length];
        readonly int[] paints = new int[Bootstrap.CarNames.Length];
        readonly int[] liveries = new int[Bootstrap.CarNames.Length];
        readonly Queue<int> queue = new Queue<int>();
        Camera booth;
        bool busy;

        public void Register(int index, RawImage target) { targets[index] = target; target.enabled = false; }

        // kartu Museum Mobil: target foto terpisah, mobilnya sama (fosil arsip)
        readonly Dictionary<int, RawImage> museumTargets = new Dictionary<int, RawImage>();
        public void RegisterMuseum(int index, RawImage target) { museumTargets[index] = target; target.enabled = false; }
        public void RequestMuseum(int i, int paint, int livery) => Request(i, paint, livery);

        public void Request(int i, int paint, int livery)
        {
            string key = paint + ":" + livery;
            paints[i] = paint; liveries[i] = livery; wanted[i] = key;
            if (shown[i] != key && !queue.Contains(i)) queue.Enqueue(i);
        }

        // daftar vertikal GARASI: target kedua untuk mobil yang sama
        readonly Dictionary<int, RawImage> garasiTargets = new Dictionary<int, RawImage>();
        public void RegisterGarasi(int index, RawImage target) { garasiTargets[index] = target; target.enabled = false; }
        public void RequestGarasi(int i, int paint, int livery)
        {
            // sudah pernah difoto untuk layar lain: pakai lagi; belum ada foto: foto ulang
            if (garasiTargets.TryGetValue(i, out var g) && g != null && g.texture == null)
            {
                if (shown[i] == paint + ":" + livery && targets[i] != null && targets[i].texture != null)
                {
                    g.texture = targets[i].texture;
                    g.enabled = true;
                }
                else shown[i] = null;
            }
            Request(i, paint, livery);
        }

        // dipakai setelah "BALIK ARAH MOBIL"
        public void Invalidate()
        {
            for (int i = 0; i < wanted.Length; i++)
            {
                if (wanted[i] == null) continue;
                shown[i] = null;
                if (!queue.Contains(i)) queue.Enqueue(i);
            }
        }

        void Update()
        {
            if (!busy && queue.Count > 0) StartCoroutine(Shoot(queue.Dequeue()));
        }

        void OnDisable() { busy = false; }

        IEnumerator Shoot(int i)
        {
            busy = true;
            if (booth == null) BuildCamera();
            var rig = CarRig.Create("CarPlayer", Palette.Paints[paints[i]].col, liveries[i],
                isPlayer: false, hero: true, modelKey: Bootstrap.CarModelKeys[i]);
            rig.gameObject.name = "ThumbMobil";   // awalan khusus: tidak ikut diberi lampu balap
            // modif body/stiker dihapus: thumbnail mobil polos + cat saja
            rig.transform.position = Booth;
            rig.transform.localScale = new Vector3(Bootstrap.CarScale[i, 0], Bootstrap.CarScale[i, 1], Bootstrap.CarScale[i, 2]);
            foreach (var p in rig.GetComponentsInChildren<ParticleSystem>(true)) p.gameObject.SetActive(false);
            foreach (var l in rig.GetComponentsInChildren<Light>(true)) l.enabled = false;
            foreach (var t in rig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;

            var rt = RenderTexture.GetTemporary(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            Frame(rig);
            booth.targetTexture = rt;
            booth.enabled = true;
            yield return null;
            yield return new WaitForEndOfFrame();

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Thumb_" + i, wrapMode = TextureWrapMode.Clamp };
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = prev;
            booth.enabled = false;
            booth.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(rig.gameObject);

            if (targets[i] != null)
            {
                if (targets[i].texture != null) Destroy(targets[i].texture);
                targets[i].texture = tex;
                targets[i].enabled = true;
            }
            if (garasiTargets.TryGetValue(i, out var garasi) && garasi != null)
            {
                garasi.texture = tex;
                garasi.enabled = true;
            }
            if (museumTargets.TryGetValue(i, out var museum) && museum != null)
            {
                museum.texture = tex;
                museum.enabled = true;
            }
            shown[i] = paints[i] + ":" + liveries[i];
            if (shown[i] != wanted[i] && !queue.Contains(i)) queue.Enqueue(i);
            yield return null;   // tunggu rig lama benar-benar terhapus
            busy = false;
        }

        void BuildCamera()
        {
            var go = new GameObject("KameraThumbnail");
            booth = go.AddComponent<Camera>();
            booth.enabled = false;
            booth.clearFlags = CameraClearFlags.SolidColor;
            booth.backgroundColor = new Color(0.035f, 0.085f, 0.16f, 1f);
            booth.cullingMask = 1 << Layer;
            booth.fieldOfView = 24f;
            booth.aspect = (float)W / H;
            booth.nearClipPlane = 0.3f;
            booth.farClipPlane = 60f;
            booth.depth = -20f;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
        }

        void Frame(CarRig rig)
        {
            var renderers = rig.GetComponentsInChildren<MeshRenderer>();
            var b = new Bounds(Booth + Vector3.up * 0.6f, new Vector3(2f, 1.2f, 4.5f));
            bool first = true;
            foreach (var r in renderers)
            {
                if (!r.enabled || r.name == "NeonKolong" || r.name.StartsWith("Decal")) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            const float yaw = 38f;
            float width = Mathf.Abs(b.size.z * Mathf.Sin(yaw * Mathf.Deg2Rad)) + Mathf.Abs(b.size.x * Mathf.Cos(yaw * Mathf.Deg2Rad));
            float tanH = Mathf.Tan(booth.fieldOfView * 0.5f * Mathf.Deg2Rad) * booth.aspect;
            float dist = width * 0.5f / tanH * 1.08f + b.size.z * 0.25f;
            Vector3 dir = Quaternion.Euler(-13f, yaw, 0f) * Vector3.forward;   // 3/4 depan
            booth.transform.position = b.center + dir * dist;
            booth.transform.LookAt(b.center);
        }
    }
}
