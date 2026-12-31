using UnityEngine;

namespace MidnightRush.CameraSystem
{
    /// <summary>Driver-eye camera. It never writes the Camera; CameraRig applies its Pose.</summary>
    public sealed class CockpitCamMode
    {
        public Vector3 EyeLocal = new Vector3(-0.36f, 1.12f, -0.58f);
        public float LookIntoTurn = 1.6f;
        public float LateralHeadTilt = 2.1f;
        public float LongitudinalHeadTilt = 1.25f;
        public float NitroHeadBack = 0.03f;
        public float RotationSharpness = 18f;

        private Quaternion smoothedRotation = Quaternion.identity;
        private bool initialized;

        public void Reset()
        {
            initialized = false;
        }

        public CameraRig.Pose Evaluate(
            Transform car,
            CameraRig.Telemetry telemetry,
            Transform eyeAnchor,
            float steerSmoothed,
            float speed01,
            float nitro01,
            Vector3 vibration,
            float dt)
        {
            Vector3 eye = eyeAnchor != null ? eyeAnchor.position : car.TransformPoint(EyeLocal);
            eye -= car.forward * (NitroHeadBack * nitro01);
            Vector3 lookAt = eye + car.forward * 3f + car.right * (steerSmoothed * 0.35f);
            Quaternion targetRotation = Quaternion.LookRotation(lookAt - eye, car.up);
            targetRotation *= Quaternion.Euler(
                Mathf.Clamp(telemetry.LongitudinalG, -2f, 2f) * LongitudinalHeadTilt,
                steerSmoothed * LookIntoTurn,
                Mathf.Clamp(-telemetry.LateralG, -2f, 2f) * LateralHeadTilt);

            if (!initialized)
            {
                smoothedRotation = targetRotation;
                initialized = true;
            }
            else
            {
                smoothedRotation = Quaternion.Slerp(smoothedRotation, targetRotation, 1f - Mathf.Exp(-RotationSharpness * dt));
            }

            return new CameraRig.Pose
            {
                Position = eye + vibration,
                Rotation = smoothedRotation,
                FieldOfView = 58f + speed01 * 3f + nitro01 * 5f,
                NearClip = 0.03f,
                FarClip = 450f
            };
        }
    }
}
