// =============================================================================
//  Midnight Rush v0.4.2 - MRRaceCamera: kamera balap (menggantikan CameraRig di Game.cs).
//   - KEJAR  : jarak ke mobil tetap di semua kecepatan (mobil tidak lagi mengecil saat ngebut),
//              rasa cepat datang dari FOV yang melebar.
//   - BUMPER : sudut depan bersih, tanpa interior kokpit yang menutupi layar.
//  Pilihan tersimpan di PlayerPrefs "MR_CAM".
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    [DefaultExecutionOrder(10000)] // setelah semua script lain: pemilik terakhir transform kamera
    public class MRRaceCamera : MonoBehaviour
    {
        const string Pref = "MR_CAM";

        public float Distance = 5.9f;
        public float Height = 2.15f;
        public float BaseFov = 56f;
        public static System.Func<Vector3, float> Lantai;   // tinggi minimum kamera (arena berbukit)
        public static float PengaliGerak = 1f;   // P10 G4: <1 = guncangan & FOV nitro dikurangi

        Camera cam;
        CarRig car;
        float yaw, speed01, nitro, shake, fov;
        bool bumper, nitroOn;

        public static MRRaceCamera Create(Camera cam, CarRig car)
        {
            var rc = cam.gameObject.AddComponent<MRRaceCamera>();
            rc.cam = cam;
            rc.car = car;
            rc.yaw = car.transform.eulerAngles.y;
            rc.fov = rc.BaseFov;
            rc.bumper = PlayerPrefs.GetInt(Pref, 0) == 1;
            rc.ShowModel(!rc.bumper);
            rc.LateUpdate();
            return rc;
        }

        public void Toggle()
        {
            bumper = !bumper;
            PlayerPrefs.SetInt(Pref, bumper ? 1 : 0);
            ShowModel(!bumper);
        }

        public void SetState(float speedKmh, bool nitroActive)
        {
            speed01 = Mathf.Clamp01(speedKmh / 300f);
            nitroOn = nitroActive;
        }

        public void AddShake(float amount) => shake = Mathf.Max(shake, Mathf.Clamp01(amount) * PengaliGerak);

        public void Dispose()
        {
            ShowModel(true);
            enabled = false;
            Destroy(this);
        }

        void ShowModel(bool visible)
        {
            if (car != null && car.ModelRoot != null) car.ModelRoot.gameObject.SetActive(visible);
        }

        void LateUpdate()
        {
            if (cam == null || car == null) return;
            float dt = Time.deltaTime;
            var t = car.transform;

            yaw = Mathf.LerpAngle(yaw, t.eulerAngles.y, 1f - Mathf.Exp(-7f * dt));
            nitro = Mathf.Lerp(nitro, nitroOn ? 1f : 0f, 1f - Mathf.Exp(-5f * dt));
            fov = Mathf.Lerp(fov, BaseFov + 10f * speed01 + 7f * PengaliGerak * nitro, 1f - Mathf.Exp(-4f * dt));
            shake = Mathf.Max(0f, shake - dt * 1.4f);

            Vector3 pos, look;
            if (bumper)
            {
                float nose = car.Bounds.size.z > 1f ? car.Bounds.size.z * 0.5f : 2.2f;
                Vector3 fwd = t.forward;
                pos = t.position + fwd * (nose * 0.7f) + Vector3.up * 1.05f;
                look = pos + fwd * 12f - Vector3.up * 0.7f;
            }
            else
            {
                Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                pos = t.position - fwd * Distance + Vector3.up * Height;
                look = t.position + fwd * 4.5f + Vector3.up * 0.85f;
            }

            if (shake > 0.01f && dt > 0f) pos += Random.insideUnitSphere * (shake * 0.3f);

            if (Lantai != null) pos.y = Mathf.Max(pos.y, Lantai(pos));

            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
            cam.fieldOfView = fov + (bumper ? 8f : 0f);
        }
    }
}
