// =============================================================================
//  Midnight Rush - Gerbang B (B2): visual traffic Cikampek-Purwakarta.
//  Gerak & keputusan ada di MRTrafficLogika; kelas ini hanya memasang mobil 3D.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public class MRTraffic : MonoBehaviour
    {
        readonly List<CarRig> rigs = new List<CarRig>();
        MRTrafficLogika logika;
        Spline spline;

        public int JumlahAktif => rigs.Count;
        public MRTrafficLogika Logika => logika;   // dibaca polisi untuk menghindar
        public CarRig Rig(int i) => rigs[i];

        public void Spawn(Spline splineKota, int playerCar, int playerPaint, int kualitas, float sPemain, MRTrafficData data = null)
        {
            Bersihkan();
            spline = splineKota;
            var ta = Resources.Load<TextAsset>("GerbangB/traffic-kota-neon");
            logika = new MRTrafficLogika(data ?? (ta != null ? JsonUtility.FromJson<MRTrafficData>(ta.text) : null));
            var jml = logika.Data.jumlahPerKualitas;
            logika.Isi(spline.Length, jml[Mathf.Clamp(kualitas, 0, jml.Length - 1)], sPemain, new System.Random());

            int car = 0, paint = 0;
            for (int i = 0; i < logika.Mobil.Count; i++)
            {
                // tidak kembar dengan mobil & cat pemain; traffic hanya mobil
                // aktif (9 mobil pertama arsip museum tidak ikut jalan)
                car = MRMuseumMobil.IndeksAktif[(System.Array.IndexOf(MRMuseumMobil.IndeksAktif, car) + 1) % MRMuseumMobil.IndeksAktif.Length];
                if (car == MRDragonMarch.Indeks) car = MRMuseumMobil.IndeksAktif[0];   // eksklusif, bukan traffic
                if (car == playerCar) car = MRMuseumMobil.IndeksAktif[(System.Array.IndexOf(MRMuseumMobil.IndeksAktif, car) + 1) % MRMuseumMobil.IndeksAktif.Length];
                paint = (paint + 3) % Palette.Paints.Length;
                if (paint == playerPaint) paint = (paint + 1) % Palette.Paints.Length;
                var rig = CarRig.Create("CarAI", Palette.Paints[paint].col, 0, isPlayer: false, modelKey: Bootstrap.CarModelKeys[car]);
                rig.gameObject.name = "Traffic_" + i;
                rig.transform.localScale = new Vector3(Bootstrap.CarScale[car, 0], Bootstrap.CarScale[car, 1], Bootstrap.CarScale[car, 2]);
                try { CarContactShadow.Attach(rig.gameObject, 0.82f); }
                catch (System.Exception e) { Debug.LogWarning("[MR_TRAFFIC] bayangan dilewati: " + e.Message); }
                rigs.Add(rig);
            }
            Pasang(0f);
        }

        public void Tick(float dt, float sPemain, float latPemain)
        {
            if (logika == null) return;
            logika.Tick(dt, sPemain, latPemain);
            Pasang(dt);
        }

        void Pasang(float dt)
        {
            for (int i = 0; i < rigs.Count; i++)
            {
                var m = logika.Mobil[i];
                spline.SampleAt(m.S, out var p, out var t, out _);
                Vector3 r = Vector3.Cross(Vector3.up, t).normalized;
                rigs[i].transform.position = p + r * m.Lane;
                float yaw = Mathf.Atan2(t.x, t.z) * Mathf.Rad2Deg + (m.LaneTarget - m.Lane) * 2.5f;
                rigs[i].transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                rigs[i].SetBrake(m.Speed < m.Desired - 1.5f ? 1f : 0f);
                rigs[i].Animate(m.Speed, 0f, false, false, dt, Time.time, t * m.Speed);
            }
        }

        // traffic ikut melambat setelah disenggol pemain
        public void Senggol(int i)
        {
            if (logika != null && i >= 0 && i < logika.Mobil.Count) logika.Mobil[i].Speed *= 0.6f;
        }

        public void Tampilkan(bool ya)
        {
            foreach (var r in rigs) if (r != null) r.gameObject.SetActive(ya);
        }

        public void Bersihkan()
        {
            foreach (var r in rigs) if (r != null) Destroy(r.gameObject);
            rigs.Clear();
            logika = null;
        }

        void OnDestroy() => Bersihkan();
    }
}
