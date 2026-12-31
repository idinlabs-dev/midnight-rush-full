using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.CameraSystem
{
    /// <summary>
    /// Analytic two-bone IK and hand animation. Targets are GripL/GripR on the
    /// steering assembly; hands are never parented to the wheel.
    /// </summary>
    public sealed class DriverArms : IDisposable
    {
        public GameObject Root { get; private set; }
        public LimbMeshBuilder.ArmRig Left { get; private set; }
        public LimbMeshBuilder.ArmRig Right { get; private set; }

        private Transform car;
        private CockpitBuilder cockpit;
        private MaterialPropertyBlock propertyBlock;
        private bool disposed;

        public static DriverArms Create(Transform car, CockpitBuilder cockpit, CockpitTextures textures, CameraRig.QualityTier tier)
        {
            DriverArms imported = TryCreateImported(car, cockpit);
            if (imported != null) return imported;

            DriverArms arms = new DriverArms
            {
                car = car,
                cockpit = cockpit,
                propertyBlock = new MaterialPropertyBlock(),
                Root = new GameObject("DriverArms_Procedural")
            };
            arms.Root.transform.SetParent(car, false);
            arms.Root.layer = 8;
            arms.Left = LimbMeshBuilder.Build(arms.Root.transform, true, textures, tier);
            arms.Right = LimbMeshBuilder.Build(arms.Root.transform, false, textures, tier);
            // Left-hand-drive coupe: shoulders are below/behind the eye and mostly off-screen.
            arms.Left.ShoulderLocal = new Vector3(-0.62f, 0.84f, -0.28f);
            arms.Right.ShoulderLocal = new Vector3(-0.10f, 0.84f, -0.28f);
            return arms;
        }

        private static DriverArms TryCreateImported(Transform car, CockpitBuilder cockpit)
        {
            GameObject prefab = Resources.Load<GameObject>("Models/Cockpit/DriverArms");
            if (prefab == null) return null;

            GameObject root = new GameObject("DriverArms_Imported");
            root.transform.SetParent(car, false);
            root.layer = 8;
            GameObject instance = UnityEngine.Object.Instantiate(prefab, root.transform);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            SkinnedMeshRenderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (renderers.Length < 2)
            {
                DestroyObject(root);
                return null;
            }

            SkinnedMeshRenderer leftRenderer = null;
            SkinnedMeshRenderer rightRenderer = null;
            for (int i = 0; i < renderers.Length; i++)
            {
                string name = renderers[i].name.ToLowerInvariant();
                if (leftRenderer == null && (name.Contains("left") || name.EndsWith("_l") || name.Contains(".l"))) leftRenderer = renderers[i];
                if (rightRenderer == null && (name.Contains("right") || name.EndsWith("_r") || name.Contains(".r"))) rightRenderer = renderers[i];
            }
            if (leftRenderer == null) leftRenderer = renderers[0];
            if (rightRenderer == null) rightRenderer = renderers[1];

            LimbMeshBuilder.ArmRig left = BindImported(leftRenderer, true, car);
            LimbMeshBuilder.ArmRig right = BindImported(rightRenderer, false, car);
            if (left == null || right == null)
            {
                DestroyObject(root);
                return null;
            }
            DriverArms arms = new DriverArms
            {
                car = car,
                cockpit = cockpit,
                propertyBlock = new MaterialPropertyBlock(),
                Root = root,
                Left = left,
                Right = right
            };
            return arms;
        }

        private static LimbMeshBuilder.ArmRig BindImported(SkinnedMeshRenderer renderer, bool left, Transform car)
        {
            if (renderer == null || renderer.bones == null) return null;
            string side = left ? "Left" : "Right";
            Transform shoulder = FindBone(renderer.bones, side + "Shoulder", side + "Arm", "mixamorig:" + side + "Shoulder");
            Transform elbow = FindBone(renderer.bones, side + "ForeArm", side + "Forearm", "mixamorig:" + side + "ForeArm");
            Transform wrist = FindBone(renderer.bones, side + "Hand", "mixamorig:" + side + "Hand");
            Transform twist = FindBone(renderer.bones, side + "ForeArmTwist", side + "ForearmTwist", "mixamorig:" + side + "ForeArmTwist");
            if (shoulder == null || elbow == null || wrist == null) return null;
            if (twist == null) twist = elbow;

            LimbMeshBuilder.ArmRig rig = new LimbMeshBuilder.ArmRig
            {
                Root = renderer.gameObject,
                Renderer = renderer,
                Mesh = renderer.sharedMesh,
                Bones = renderer.bones,
                Shoulder = shoulder,
                Elbow = elbow,
                ForeTwist = twist,
                Wrist = wrist,
                Fingers = new LimbMeshBuilder.FingerRig[0],
                UpperLength = Mathf.Max(0.05f, Vector3.Distance(shoulder.position, elbow.position)),
                LowerLength = Mathf.Max(0.05f, Vector3.Distance(elbow.position, wrist.position)),
                ShoulderLocal = car.InverseTransformPoint(shoulder.position),
                Imported = true
            };
            return rig;
        }

        private static Transform FindBone(Transform[] bones, params string[] names)
        {
            for (int i = 0; i < bones.Length; i++)
            for (int j = 0; j < names.Length; j++)
            {
                if (bones[i] == null) continue;
                if (string.Equals(bones[i].name, names[j], StringComparison.OrdinalIgnoreCase)) return bones[i];
                if (bones[i].name.IndexOf(names[j], StringComparison.OrdinalIgnoreCase) >= 0) return bones[i];
            }
            return null;
        }

        public void Tick(CameraRig.Telemetry telemetry, float wheelAngle, float nitro01, Vector3 vibration, float dt)
        {
            if (disposed || Root == null || !Root.activeSelf) return;
            float drift = telemetry.IsDrifting ? Mathf.Clamp01(Mathf.Abs(telemetry.SlipAngle) / 35f) : 0f;
            SolveArm(Left, cockpit.GripL, true, telemetry, drift, nitro01, vibration);
            SolveArm(Right, cockpit.GripR, false, telemetry, drift, nitro01, vibration);
        }

        private void SolveArm(
            LimbMeshBuilder.ArmRig arm,
            Transform grip,
            bool left,
            CameraRig.Telemetry telemetry,
            float drift,
            float nitro01,
            Vector3 vibration)
        {
            if (arm == null || grip == null) return;
            Vector3 shoulder = car.TransformPoint(arm.ShoulderLocal);
            shoulder += car.right * Mathf.Clamp(telemetry.LateralG, -2f, 2f) * 0.012f;
            Vector3 target = grip.position + vibration;
            Vector3 toTarget = target - shoulder;
            float distance = Mathf.Clamp(toTarget.magnitude, 0.05f, arm.UpperLength + arm.LowerLength - 0.005f);
            Vector3 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : car.forward;
            Vector3 pole = car.TransformDirection(new Vector3(left ? -0.65f : 0.65f, -1f, 0.15f)).normalized;
            Vector3 bend = pole - direction * Vector3.Dot(pole, direction);
            if (bend.sqrMagnitude < 0.0001f) bend = -car.up;
            bend.Normalize();

            float l1 = arm.UpperLength;
            float l2 = arm.LowerLength;
            float cosShoulder = Mathf.Clamp((l1 * l1 + distance * distance - l2 * l2) / (2f * l1 * distance), -1f, 1f);
            float shoulderAngle = Mathf.Acos(cosShoulder);
            Vector3 elbow = shoulder + direction * (Mathf.Cos(shoulderAngle) * l1) + bend * (Mathf.Sin(shoulderAngle) * l1);
            elbow += car.up * (0.02f + 0.01f * drift) * drift + vibration * 0.45f;

            Quaternion wristRotation = grip.rotation;
            arm.Shoulder.position = shoulder;
            arm.Shoulder.rotation = Quaternion.LookRotation(direction, pole);
            arm.Elbow.position = elbow;
            arm.Elbow.rotation = Quaternion.LookRotation(target - elbow, pole);
            arm.ForeTwist.position = Vector3.Lerp(elbow, target, 0.30f);
            arm.ForeTwist.rotation = Quaternion.Slerp(arm.Elbow.rotation, wristRotation, 0.45f);
            arm.Wrist.position = target;
            arm.Wrist.rotation = wristRotation;

            UpdateFingers(arm, nitro01);
        }

        private static void UpdateFingers(LimbMeshBuilder.ArmRig arm, float nitro01)
        {
            if (arm.Fingers == null) return;
            for (int f = 0; f < arm.Fingers.Length; f++)
            {
                LimbMeshBuilder.FingerRig finger = arm.Fingers[f];
                float curl = (finger.BaseCurl + 22f) * (1f + nitro01 * 0.10f);
                for (int j = 0; j < finger.Joints.Length; j++)
                {
                    Transform joint = finger.Joints[j];
                    joint.position = arm.Wrist.TransformPoint(finger.LocalPositions[j]);
                    joint.rotation = arm.Wrist.rotation * Quaternion.AngleAxis(curl * (j + 1) * 0.55f, finger.CurlAxis);
                }
            }
        }

        public void SetLightSweep(float sweep)
        {
            if (propertyBlock == null) return;
            Color color = Color.Lerp(new Color(0.72f, 0.72f, 0.72f, 1f), Color.white, Mathf.Clamp01(sweep));
            SetRendererLight(Left == null ? null : Left.Renderer, color);
            SetRendererLight(Right == null ? null : Right.Renderer, color);
        }

        private void SetRendererLight(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            propertyBlock.Clear();
            propertyBlock.SetColor("_BaseColor", color);
            propertyBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(propertyBlock);
        }

        public void SetVisible(bool visible)
        {
            if (Root != null && Root.activeSelf != visible) Root.SetActive(visible);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            DestroyArm(Left);
            DestroyArm(Right);
            Left = null;
            Right = null;
            if (Root != null) DestroyObject(Root);
        }

        private static void DestroyArm(LimbMeshBuilder.ArmRig arm)
        {
            if (arm == null) return;
            if (!arm.Imported && arm.Mesh != null) DestroyObject(arm.Mesh);
            if (arm.Root != null) DestroyObject(arm.Root);
        }

        private static void DestroyObject(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
