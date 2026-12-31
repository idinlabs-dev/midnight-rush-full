using System;
using UnityEngine;

namespace MidnightRush.CameraSystem
{
    /// <summary>Medium-distance spring chase camera with collision and turn look-ahead.</summary>
    public sealed class ChaseCamMode
    {
        [Header("Framing")]
        public float Distance = 5.0f;
        public float Height = 1.65f;
        public float HighSpeedDistance = 0.6f;
        public float PivotHeight = 0.72f;
        public float LookHeight = 0.68f;
        public float LookAhead = 2.6f;
        public float SpeedLookAhead = 3.8f;
        public float TurnLookAhead = 1.25f;

        [Header("Spring")]
        public float PositionSmoothTime = 0.11f;
        public float RotationSharpness = 12f;
        public float CollisionRadius = 0.25f;
        public float MinimumCollisionDistance = 0.75f;
        public LayerMask CollisionMask = ~(1 << 8);
        public Func<Vector3, Vector3> RoadPositionClamp;

        private Vector3 positionVelocity;
        private Vector3 smoothedPosition;
        private Quaternion smoothedRotation = Quaternion.identity;
        private bool initialized;

        public void Reset()
        {
            initialized = false;
            positionVelocity = Vector3.zero;
        }

        public CameraRig.Pose Evaluate(
            Transform car,
            CameraRig.Telemetry telemetry,
            float steerSmoothed,
            float speed01,
            float nitro01,
            Vector3 vibration,
            float dt)
        {
            Vector3 pivot = car.TransformPoint(new Vector3(0f, PivotHeight, 0f));
            float distance = Distance + HighSpeedDistance * speed01 + nitro01 * 0.18f;
            Vector3 desired = car.position - car.forward * distance + car.up * Height;

            if (!initialized)
            {
                smoothedPosition = desired;
                smoothedRotation = Quaternion.LookRotation(car.forward, car.up);
                initialized = true;
            }

            smoothedPosition = Vector3.SmoothDamp(smoothedPosition, desired, ref positionVelocity, PositionSmoothTime, Mathf.Infinity, dt);
            Vector3 offset = smoothedPosition - pivot;
            float offsetLength = offset.magnitude;
            if (offsetLength > 0.001f)
            {
                Vector3 direction = offset / offsetLength;
                if (Physics.SphereCast(pivot, CollisionRadius, direction, out RaycastHit hit, offsetLength, CollisionMask, QueryTriggerInteraction.Ignore))
                {
                    float safeDistance = Mathf.Max(MinimumCollisionDistance, hit.distance - CollisionRadius);
                    smoothedPosition = pivot + direction * Mathf.Min(offsetLength, safeDistance);
                    positionVelocity = Vector3.zero;
                }
            }

            if (RoadPositionClamp != null) smoothedPosition = RoadPositionClamp(smoothedPosition);

            Vector3 lookAt = car.TransformPoint(new Vector3(0f, LookHeight, 0f))
                + car.forward * (LookAhead + SpeedLookAhead * speed01)
                + car.right * steerSmoothed * TurnLookAhead;
            Vector3 lookDirection = lookAt - smoothedPosition;
            if (lookDirection.sqrMagnitude > 0.0001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection.normalized, car.up);
                smoothedRotation = Quaternion.Slerp(smoothedRotation, targetRotation, 1f - Mathf.Exp(-RotationSharpness * dt));
            }

            return new CameraRig.Pose
            {
                Position = smoothedPosition + vibration,
                Rotation = smoothedRotation,
                FieldOfView = 54f + speed01 * 6f + nitro01 * 9f,
                NearClip = 0.3f,
                FarClip = 600f
            };
        }
    }
}
