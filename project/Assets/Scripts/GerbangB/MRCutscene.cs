// =============================================================================
//  Midnight Rush - Gerbang B (B4): cutscene in-engine sebelum balap. Tanpa MP4.
//  low-angle knalpot -> orbit bodi -> pan ke rival, letterbox + judul misi &
//  nama Raja + tombol LEWATI. Preset: Resources/GerbangB/cutscene-preset.json.
//  Selesai/dilewati: kamera di-blend 0,25 detik ke MRRaceCamera.
// =============================================================================
using System;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    [Serializable]
    public class MRCutsceneShot
    {
        public string nama, jenis;
        public float durasi, fov, fovAkhir;
        public Vector3 dari, ke, lihatDari, lihatKe;
    }

    [Serializable] public class MRCutsceneArena { public string misi, raja; }
    [Serializable] public class MRCutsceneData { public MRCutsceneShot[] shots; public MRCutsceneArena[] arena; }

    [DefaultExecutionOrder(10001)]   // sesudah MRRaceCamera supaya blend-out menang
    public class MRCutscene : MonoBehaviour
    {
        public const float DurasiMaks = 4f;
        const float WaktuBar = 0.3f, WaktuBlend = 0.25f, TinggiBar = 0.12f;

        public bool SedangJalan { get; private set; }

        static MRCutsceneData data;
        Camera cam;
        Transform pemain, rival;
        Action selesai;
        float t, total;
        int lewatiFrame;

        GameObject ui;
        RectTransform barAtas, barBawah;
        CanvasGroup isi;

        Vector3 blendPos; Quaternion blendRot; float blendFov, blend = 1f;

        public static MRCutsceneData Data
        {
            get
            {
                if (data == null)
                {
                    var ta = Resources.Load<TextAsset>("GerbangB/cutscene-preset");
                    if (ta != null) data = JsonUtility.FromJson<MRCutsceneData>(ta.text);
                }
                return data;
            }
        }

        public void Mulai(Camera kamera, Transform mobilPemain, Transform mobilRival, Canvas canvas, Font font,
                          string judul, string subjudul, Action onSelesai)
        {
            Batalkan();
            cam = kamera; pemain = mobilPemain; rival = mobilRival != null ? mobilRival : mobilPemain;
            selesai = onSelesai;
            total = 0f;
            if (Data != null && Data.shots != null) foreach (var s in Data.shots) total += s.durasi;
            if (total <= 0f) { selesai?.Invoke(); return; }   // preset hilang: langsung countdown
            t = 0f; blend = 1f;
            lewatiFrame = Time.frameCount;
            SedangJalan = true;
            BangunUi(canvas, font, judul, subjudul);
            Terapkan(0f);
        }

        public void Lewati() { Selesaikan(); }

        // keluar ke menu / mulai ulang: buang UI tanpa memanggil callback
        public void Batalkan()
        {
            SedangJalan = false; blend = 1f; selesai = null;
            if (ui != null) { Destroy(ui); ui = null; }
        }

        void Selesaikan()
        {
            if (!SedangJalan) return;
            SedangJalan = false;
            if (ui != null) { Destroy(ui); ui = null; }
            blendPos = cam.transform.position; blendRot = cam.transform.rotation; blendFov = cam.fieldOfView;
            blend = 0f;
            var cb = selesai; selesai = null;
            cb?.Invoke();    // membuat MRRaceCamera
        }

        void LateUpdate()
        {
            if (SedangJalan)
            {
                if (Time.frameCount > lewatiFrame + 1)   // abaikan lonjakan dt setelah arena dibangun
                    t += Mathf.Min(Time.deltaTime, 0.05f);
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return)) { Lewati(); return; }
                // total selalu <= 4 detik walau preset diubah
                float skala = Mathf.Min(1f, DurasiMaks / total);
                if (t >= total * skala) { Selesaikan(); return; }
                Terapkan(t / skala);
                float masuk = Mathf.SmoothStep(0f, 1f, t / WaktuBar);
                barAtas.anchorMin = new Vector2(0f, 1f - TinggiBar * masuk);
                barBawah.anchorMax = new Vector2(1f, TinggiBar * masuk);
                isi.alpha = masuk;
            }
            else if (blend < 1f && cam != null)
            {
                blend += Mathf.Min(Time.deltaTime, 0.05f) / WaktuBlend;
                float k = Mathf.SmoothStep(0f, 1f, blend);
                cam.transform.position = Vector3.Lerp(blendPos, cam.transform.position, k);
                cam.transform.rotation = Quaternion.Slerp(blendRot, cam.transform.rotation, k);
                cam.fieldOfView = Mathf.Lerp(blendFov, cam.fieldOfView, k);
            }
        }

        static Vector3 Dunia(Transform mobil, Vector3 lokal) =>
            mobil.position + Quaternion.Euler(0f, mobil.eulerAngles.y, 0f) * lokal;   // abaikan skala mobil

        void Terapkan(float waktu)
        {
            if (cam == null || pemain == null) return;
            var shots = Data.shots;
            int i = 0;
            while (i < shots.Length - 1 && waktu >= shots[i].durasi) { waktu -= shots[i].durasi; i++; }
            var s = shots[i];
            float k = Mathf.SmoothStep(0f, 1f, waktu / Mathf.Max(0.01f, s.durasi));

            Vector3 pos, lihat;
            if (s.jenis == "orbit")
            {
                float sudut = Mathf.Lerp(s.dari.x, s.ke.x, k) * Mathf.Deg2Rad;
                float tinggi = Mathf.Lerp(s.dari.y, s.ke.y, k), r = Mathf.Lerp(s.dari.z, s.ke.z, k);
                pos = Dunia(pemain, new Vector3(Mathf.Sin(sudut) * r, tinggi, Mathf.Cos(sudut) * r));
                lihat = Dunia(pemain, Vector3.Lerp(s.lihatDari, s.lihatKe, k));
            }
            else if (s.jenis == "pan")
            {
                pos = Vector3.Lerp(Dunia(pemain, s.dari), Dunia(rival, s.ke), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
                lihat = Vector3.Lerp(Dunia(pemain, s.lihatDari), Dunia(rival, s.lihatKe), Mathf.SmoothStep(0f, 1f, k * 1.35f));
            }
            else
            {
                pos = Dunia(pemain, Vector3.Lerp(s.dari, s.ke, k));
                lihat = Dunia(pemain, Vector3.Lerp(s.lihatDari, s.lihatKe, k));
            }
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(lihat - pos, Vector3.up);
            cam.fieldOfView = Mathf.Lerp(s.fov, s.fovAkhir > 0f ? s.fovAkhir : s.fov, k);
        }

        // ---------------- UI ----------------
        static RectTransform Kotak(Transform induk, string nama, Vector2 min, Vector2 max)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = min; rt.anchorMax = max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        static void Teks(Transform induk, Font font, string teks, int ukuran, Color warna, Vector2 min, Vector2 max)
        {
            var x = Kotak(induk, "Teks", min, max).gameObject.AddComponent<Text>();
            x.font = font; x.text = teks; x.fontSize = ukuran; x.color = warna;
            x.fontStyle = FontStyle.BoldAndItalic;
            x.alignment = TextAnchor.MiddleLeft;
            x.horizontalOverflow = HorizontalWrapMode.Overflow;
            x.verticalOverflow = VerticalWrapMode.Overflow;
            x.raycastTarget = false;
        }

        void BangunUi(Canvas canvas, Font font, string judul, string subjudul)
        {
            var root = Kotak(canvas.transform, "Cutscene", Vector2.zero, Vector2.one);
            ui = root.gameObject;
            barAtas = Kotak(root, "BarAtas", new Vector2(0f, 1f), Vector2.one);
            barAtas.gameObject.AddComponent<Image>().color = Color.black;
            barBawah = Kotak(root, "BarBawah", Vector2.zero, new Vector2(1f, 0f));
            barBawah.gameObject.AddComponent<Image>().color = Color.black;

            var teks = Kotak(root, "Isi", Vector2.zero, Vector2.one);
            isi = teks.gameObject.AddComponent<CanvasGroup>();
            isi.alpha = 0f;
            Teks(teks, font, judul, 54, Color.white, new Vector2(0.05f, 0.21f), new Vector2(0.9f, 0.27f));
            Teks(teks, font, subjudul, 34, new Color(0f, 0.9f, 1f), new Vector2(0.05f, 0.145f), new Vector2(0.9f, 0.20f));

            var tombol = Kotak(root, "Btn_LEWATI", new Vector2(0.80f, 0.895f), new Vector2(0.97f, 0.975f));
            var im = tombol.gameObject.AddComponent<Image>();
            UiKit.Style(im, UiKit.Round(14), new Color(0f, 0.9f, 1f, 0.95f));
            var b = tombol.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            b.onClick.AddListener(Lewati);
            Teks(tombol, font, "LEWATI  \u25B6\u25B6", 34, new Color(0.02f, 0.06f, 0.09f), new Vector2(0.14f, 0f), Vector2.one);
        }
    }
}
