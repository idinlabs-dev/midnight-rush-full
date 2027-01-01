using UnityEngine;

namespace MidnightRush
{
    public struct CarInput
    {
        public float Throttle, Brake, Steer;
        public bool Nitro;
    }

    // Fisika arcade murni (tanpa MonoBehaviour) — dipakai gameplay + sim test.
    public class CarPhysics
    {
        public Vector3 Pos;
        public Vector3 Vel;
        public float HeadingDeg;
        public float NitroMeter = 0.65f;
        public bool Drifting;
        public bool NitroActive;
        public float DriftScore;
        public float DriftChain;      // skor drift beruntun belum banked
        public float SteerVisual;     // -1..1 untuk roda depan

        public float MaxSpeed = 63f;      // m/s ≈ 227 km/jam
        public float Accel = 17f;
        public float BrakeDecel = 30f;
        // Gerbang B (upgrade). Nilai 1 = mobil stok, rasa persis seperti sebelumnya.
        public float GripMul = 1f;        // ban
        public float NitroKapasitas = 1f; // tabung nitro lebih awet
        // Gerbang E (tuning opsional). Nilai 1 = netral.
        public float DriftGripMul = 1f;
        public float NitroDorong = 1f;
        public float SteerMul = 1f;         // Pengembangan 11: handling part/tuning
        public float CuacaGrip = 1f;      // Pengembangan 9 (F10): 1 = cerah
        public float DriftIsiNitro = 1f;  // Kelas mobil: pengali isi nitro dari drift
        // Permukaan tanah & tanjakan (Bukit Halimun). Bawaan = aspal datar.
        public float PermukaanGrip = 1f;
        public float TraksiMul = 1f;
        public float RemMul = 1f;
        public float LajuMul = 1f;
        public float Hambatan = 0f;
        public float Kemiringan = 0f;

        public Vector3 Forward => Quaternion.Euler(0, HeadingDeg, 0) * Vector3.forward;
        public Vector3 Right => Quaternion.Euler(0, HeadingDeg, 0) * Vector3.right;
        public float SpeedForward => Vector3.Dot(Vel, Forward);
        public float SpeedLateral => Vector3.Dot(Vel, Right);
        public float SpeedKmh => Vel.magnitude * 3.6f;

        public void Step(CarInput input, float dt)
        {
            Vector3 fwd = Forward, right = Right;
            float vf = Vector3.Dot(Vel, fwd);
            float vr = Vector3.Dot(Vel, right);

            // --- drift state ---
            bool wantDrift = input.Brake > 0.45f && Mathf.Abs(input.Steer) > 0.45f && vf > 17f;
            if (wantDrift) Drifting = true;
            if (vf < 9f || (Mathf.Abs(input.Steer) < 0.15f && input.Brake < 0.2f)) Drifting = false;

            // --- kemudi ---
            float authority = Mathf.Clamp01(Mathf.Abs(vf) / 7f);
            float maxYaw = Mathf.Min(1.45f, 25f / Mathf.Max(9f, Mathf.Abs(vf)));
            if (Drifting) maxYaw *= 1.55f;
            float yawRate = input.Steer * maxYaw * SteerMul * authority * (vf < -0.5f ? -1f : 1f);
            HeadingDeg += yawRate * Mathf.Rad2Deg * dt;
            SteerVisual = Mathf.Lerp(SteerVisual, input.Steer, 1f - Mathf.Exp(-10f * dt));

            fwd = Forward; right = Right;

            // --- nitro ---
            NitroActive = input.Nitro && NitroMeter > 0.01f && vf > 4f;
            float topSpeed = MaxSpeed * LajuMul + (NitroActive ? 11f : 0f);
            if (NitroActive) NitroMeter = Mathf.Max(0f, NitroMeter - 0.30f / NitroKapasitas * dt);

            // --- longitudinal ---
            if (input.Throttle > 0.01f)
            {
                float curve = Mathf.Clamp01(1f - vf / topSpeed);
                vf += input.Throttle * Accel * TraksiMul * (0.25f + 0.75f * curve) * dt;
            }
            if (NitroActive) vf += 11f * NitroDorong * dt;
            if (input.Brake > 0.01f)
            {
                if (vf > 0.6f) vf -= BrakeDecel * RemMul * (Drifting ? 0.32f : 1f) * input.Brake * dt;
                else vf = Mathf.Max(-9f, vf - 9f * input.Brake * dt); // mundur
            }
            vf -= vf * (0.10f + Hambatan) * dt;          // drag + rolling + lumpur
            if (Kemiringan != 0f)
                vf -= 9.81f * 0.6f * Kemiringan / Mathf.Sqrt(1f + Kemiringan * Kemiringan) * dt;
            if (Drifting) vf -= vf * 0.16f * dt;         // scrub saat drift
            vf = Mathf.Min(vf, topSpeed + 4f);

            // --- lateral grip ---
            float grip = (Drifting ? 2.1f * DriftGripMul : 9.5f * GripMul) * CuacaGrip * PermukaanGrip;
            vr *= Mathf.Exp(-grip * dt);
            if (Drifting && vf > 12f)
            {
                float pts = Mathf.Abs(vr) * dt * 20f + dt * 34f;
                DriftScore += pts;
                DriftChain += pts;
                NitroMeter = Mathf.Min(1f, NitroMeter + 0.055f * DriftIsiNitro / NitroKapasitas * dt); // drift isi nitro
            }
            else DriftChain = 0f;

            Vel = fwd * vf + right * vr;
            float tinggi = Pos.y;          // ketinggian diatur pemilik lintasan (spline)
            Pos += Vel * dt;
            Pos.y = tinggi;
        }
    }
}
