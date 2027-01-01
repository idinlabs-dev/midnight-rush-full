// =============================================================================
//  Midnight Rush - MRLumpurMobil: bodi mobil makin kotor lumpur selama balap di
//  Bukit Halimun + cipratan dari roda belakang. Tanpa mesh/segitiga tambahan di
//  bodi: noda digambar shader MRCar lewat MaterialPropertyBlock (_Lumpur).
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public class MRLumpurMobil : MonoBehaviour
    {
        public float Jumlah { get; private set; }

        CarRig rig;
        Renderer[] renderers;
        MaterialPropertyBlock blok;
        ParticleSystem cipratan;
        float terpasang = -1f;

        static readonly int IdLumpur = Shader.PropertyToID("_Lumpur");
        static readonly int IdW2L = Shader.PropertyToID("_CarW2L");

        public static MRLumpurMobil Pasang(CarRig rig)
        {
            var m = rig.GetComponent<MRLumpurMobil>();
            if (m == null)
            {
                m = rig.gameObject.AddComponent<MRLumpurMobil>();
                m.rig = rig;
                // dikumpulkan sekali sebelum partikel dibuat
                m.renderers = rig.ModelRoot.GetComponentsInChildren<Renderer>(true);
                m.blok = new MaterialPropertyBlock();
            }
            return m;
        }

        public void Bersihkan()
        {
            Jumlah = 0f;
            if (cipratan != null) cipratan.Clear();
            Terapkan();
        }

        // dipanggil tiap frame balap: laju m/s, genangan = roda sedang di air
        public void Tambah(float laju, bool genangan, float dt)
        {
            float a = Mathf.Abs(laju);
            Jumlah = Mathf.Clamp01(Jumlah + a * dt / 2600f + (genangan ? Mathf.Clamp01(a / 25f) * 0.06f * dt : 0f));
            if (cipratan == null) BuatCipratan();
            var e = cipratan.emission;
            e.rateOverTime = a < 4f ? 0f : Mathf.Min(45f, a * (genangan ? 2.4f : 0.9f));
        }

        void BuatCipratan()
        {
            var go = new GameObject("MR_Cipratan");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.25f, -1.7f);
            go.transform.localRotation = Quaternion.Euler(-35f, 180f, 0f);
            cipratan = go.AddComponent<ParticleSystem>();
            var main = cipratan.main;
            main.startLifetime = 0.55f; main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.24f);
            main.startColor = new Color(0.24f, 0.16f, 0.09f, 0.95f);
            main.gravityModifier = 1.4f;
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = cipratan.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.7f, 0.05f, 0.1f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Res.FxMat("MR_Lumpur", Color.white, "halo", additive: false);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate() { if (Jumlah > 0f) Terapkan(); }

        void Terapkan()
        {
            if (renderers == null || (Jumlah <= 0f && terpasang <= 0f)) return;
            terpasang = Jumlah;
            var w2l = transform.worldToLocalMatrix;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                r.GetPropertyBlock(blok);
                blok.SetFloat(IdLumpur, Jumlah);
                blok.SetMatrix(IdW2L, w2l);
                r.SetPropertyBlock(blok);
            }
        }
    }
}
