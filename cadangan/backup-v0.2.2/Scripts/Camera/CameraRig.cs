using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace MidnightRush.CameraSystem
{
    /// <summary>
    /// The only component allowed to write the racing camera's transform and FOV.
    /// Create it when a race starts and Dispose it when the race ends.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public enum Mode
        {
            Medium = 0,
            Cockpit = 1
        }

        public enum QualityTier
        {
            Low = 0,
            Medium = 1,
            High = 2
        }

        [Serializable]
        public struct Telemetry
        {
            public float SteerInput;
            public float SpeedKmh;
            public float Nitro01;
            public bool NitroActive;
            public int Gear;
            public float Rpm01;
            public float SlipAngle;
            public bool IsDrifting;
            public bool OffRoad;
            public float LateralG;
            public float LongitudinalG;
        }

        public struct Pose
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public float FieldOfView;
            public float NearClip;
            public float FarClip;

            public static Pose Lerp(Pose a, Pose b, float t)
            {
                return new Pose
                {
                    Position = Vector3.LerpUnclamped(a.Position, b.Position, t),
                    Rotation = Quaternion.SlerpUnclamped(a.Rotation, b.Rotation, t),
                    FieldOfView = Mathf.LerpUnclamped(a.FieldOfView, b.FieldOfView, t),
                    NearClip = Mathf.LerpUnclamped(a.NearClip, b.NearClip, t),
                    FarClip = Mathf.LerpUnclamped(a.FarClip, b.FarClip, t)
                };
            }
        }

        public const float TransitionSeconds = 0.35f;
        public const float SteeringDegrees = 135f;
        public const string PlayerPrefsKey = "mr_cam_mode";

        [SerializeField] private QualityTier qualityTier = QualityTier.Medium;
        [SerializeField] private Mode defaultMode = Mode.Medium;

        private Camera targetCamera;
        private GameObject playerCar;
        private Component carComponent;
        private object carLook;
        private Transform carTransform;
        private Rigidbody body;
        private ChaseCamMode chase;
        private CockpitCamMode cockpit;
        private CockpitBuilder cockpitBuilder;
        private DriverArms driverArms;
        private CockpitTextures textures;

        private Renderer[] externalRenderers;
        private ShadowCastingMode[] originalShadowModes;
        private Bounds carBounds;

        private Mode activeMode;
        private Mode targetMode;
        private float transition = 1f;
        private Pose transitionStart;
        private bool initialized;
        private bool disposed;

        private Telemetry externalTelemetry;
        private bool hasExternalTelemetry;
        private bool hasManualSteer;
        private float manualSteer;
        private float smoothedSteer;
        private float steerVelocity;
        private float smoothedNitro;
        private float nitroVelocity;
        private Vector3 previousVelocity;
        private bool hasPreviousVelocity;
        private Vector3 vibration;
        private float vibrationClock;
        private float impact;

        /// <summary>
        /// Optional spline/track hook. Return the distance in metres to the nearest
        /// street light at the supplied world position. A missing hook uses a gentle
        /// procedural sweep so the cockpit remains lit without Track.cs.
        /// </summary>
        public Func<Vector3, float> StreetLightDistanceProvider { get; set; }

        /// <summary>
        /// Optional track hook for tracks whose boundaries have no colliders.
        /// Return a corrected world camera position.
        /// </summary>
        public Func<Vector3, Vector3> RoadPositionClamp { get; set; }

        public Mode CurrentMode { get { return targetMode; } }
        public QualityTier Tier { get { return qualityTier; } }
        public bool IsCockpit { get { return targetMode == Mode.Cockpit; } }
        public CockpitBuilder Cockpit { get { return cockpitBuilder; } }

        public static CameraRig Create(
            Camera camera,
            GameObject playerCar,
            Component carComponent,
            object carLook = null,
            QualityTier tier = QualityTier.Medium)
        {
            if (camera == null) throw new ArgumentNullException("camera");
            if (playerCar == null) throw new ArgumentNullException("playerCar");

            CameraRig rig = camera.GetComponent<CameraRig>();
            if (rig == null) rig = camera.gameObject.AddComponent<CameraRig>();
            rig.Initialize(camera, playerCar, carComponent, carLook, tier);
            return rig;
        }

        private void Initialize(
            Camera camera,
            GameObject car,
            Component component,
            object look,
            QualityTier tier)
        {
            Shutdown();

            disposed = false;
            initialized = true;
            targetCamera = camera;
            playerCar = car;
            carComponent = component;
            carLook = look;
            carTransform = car.transform;
            qualityTier = tier;
            body = car.GetComponent<Rigidbody>();
            if (body == null && component != null)
                body = CarTelemetryReader.ReadRigidbody(component);

            textures = CockpitTextures.Acquire();
            externalRenderers = car.GetComponentsInChildren<Renderer>(true);
            originalShadowModes = new ShadowCastingMode[externalRenderers.Length];
            for (int i = 0; i < externalRenderers.Length; i++)
                originalShadowModes[i] = externalRenderers[i].shadowCastingMode;
            carBounds = CalculateCarBounds(carTransform, externalRenderers);

            chase = new ChaseCamMode();
            cockpit = new CockpitCamMode();
            cockpitBuilder = CockpitBuilder.Create(carTransform, camera, textures, carLook, qualityTier);
            driverArms = DriverArms.Create(carTransform, cockpitBuilder, textures, qualityTier);

            activeMode = LoadMode();
            targetMode = activeMode;
            transition = 1f;
            smoothedSteer = 0f;
            smoothedNitro = 0f;
            impact = 0f;
            vibrationClock = 0f;
            hasPreviousVelocity = false;
            hasExternalTelemetry = false;

            cockpitBuilder.SetVisible(activeMode == Mode.Cockpit);
            driverArms.SetVisible(activeMode == Mode.Cockpit);
            SetBodyCockpit(activeMode == Mode.Cockpit);
        }

        private static Bounds CalculateCarBounds(Transform car, Renderer[] renderers)
        {
            Bounds bounds = new Bounds(car.position, new Vector3(2f, 1.5f, 4f));
            bool hasBounds = false;
            Collider[] colliders = car.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (!colliders[i].enabled) continue;
                if (!hasBounds)
                {
                    bounds = colliders[i].bounds;
                    hasBounds = true;
                }
                else bounds.Encapsulate(colliders[i].bounds);
            }

            if (!hasBounds)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] == null) continue;
                    if (!hasBounds)
                    {
                        bounds = renderers[i].bounds;
                        hasBounds = true;
                    }
                    else bounds.Encapsulate(renderers[i].bounds);
                }
            }

            bounds.Expand(0.2f);
            return bounds;
        }

        private void Update()
        {
#if UNITY_EDITOR
            // Editor-only convenience key; mobile uses the HUD camera button.
            if (Input.GetKeyDown(KeyCode.C)) Toggle();
#endif
        }

        private void LateUpdate()
        {
            if (!initialized || disposed || targetCamera == null || carTransform == null) return;

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Telemetry telemetry = ReadTelemetry(dt);
            float speed01 = Mathf.Clamp01(telemetry.SpeedKmh / 220f);
            float requestedNitro = telemetry.NitroActive ? Mathf.Max(0.65f, telemetry.Nitro01) : telemetry.Nitro01 * 0.35f;
            smoothedNitro = Mathf.SmoothDamp(smoothedNitro, Mathf.Clamp01(requestedNitro), ref nitroVelocity, 0.12f, Mathf.Infinity, dt);
            smoothedSteer = Mathf.SmoothDamp(smoothedSteer, Mathf.Clamp(telemetry.SteerInput, -1f, 1f), ref steerVelocity, 0.08f, Mathf.Infinity, dt);

            vibration = BuildVibration(telemetry, speed01, dt);
            float counterSteer = telemetry.IsDrifting ? Mathf.Clamp(-telemetry.SlipAngle / 35f, -1f, 1f) * 0.35f : 0f;
            float wheelAngle = Mathf.Clamp((smoothedSteer + counterSteer) * SteeringDegrees, -SteeringDegrees, SteeringDegrees);
            cockpitBuilder.SetSteering(wheelAngle, telemetry.SlipAngle, telemetry.IsDrifting);

            if (chase != null) chase.RoadPositionClamp = RoadPositionClamp;
            Pose mediumPose = chase.Evaluate(carTransform, telemetry, smoothedSteer, speed01, smoothedNitro, vibration, dt);
            Pose cockpitPose = cockpit.Evaluate(carTransform, telemetry, cockpitBuilder.EyeAnchor, smoothedSteer, speed01, smoothedNitro, vibration, dt);

            if (transition < 1f)
            {
                transition = Mathf.MoveTowards(transition, 1f, dt / TransitionSeconds);
                float blend = Mathf.SmoothStep(0f, 1f, transition);
                Pose destination = targetMode == Mode.Cockpit ? cockpitPose : mediumPose;
                ApplyPose(Pose.Lerp(transitionStart, destination, blend));
                if (transition >= 1f) activeMode = targetMode;
            }
            else
            {
                activeMode = targetMode;
                ApplyPose(targetMode == Mode.Cockpit ? cockpitPose : mediumPose);
            }

            UpdateVisibility();
            driverArms.Tick(telemetry, wheelAngle, smoothedNitro, vibration * 0.6f, dt);
            cockpitBuilder.Gauges.Tick(telemetry.SpeedKmh, telemetry.Gear, telemetry.Rpm01, telemetry.NitroActive, dt);
            float sweep = ReadStreetLightSweep();
            cockpitBuilder.SetLightSweep(sweep);
            driverArms.SetLightSweep(sweep);
            cockpitBuilder.Tick(dt);
        }

        private Telemetry ReadTelemetry(float dt)
        {
            Telemetry t = hasExternalTelemetry
                ? externalTelemetry
                : CarTelemetryReader.Read(carComponent, body);

            if (float.IsNaN(t.SpeedKmh))
                t.SpeedKmh = body == null ? 0f : Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude * 3.6f;
            if (hasManualSteer && carComponent == null) t.SteerInput = manualSteer;
            if (float.IsNaN(t.SlipAngle))
            {
                if (body != null && body.linearVelocity.sqrMagnitude > 1f)
                {
                    Vector3 flatVelocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
                    t.SlipAngle = Vector3.SignedAngle(carTransform.forward, flatVelocity.normalized, Vector3.up);
                }
                else t.SlipAngle = 0f;
            }

            if (t.Gear == int.MinValue)
                t.Gear = Mathf.Clamp(Mathf.FloorToInt(t.SpeedKmh / 45f) + 1, 1, 6);
            if (float.IsNaN(t.Rpm01))
                t.Rpm01 = Mathf.Clamp01(0.12f + t.SpeedKmh / 240f);
            if (t.NitroActive && t.Nitro01 < 0.01f) t.Nitro01 = 1f;

            if (body != null)
            {
                Vector3 velocity = body.linearVelocity;
                if (hasPreviousVelocity && dt > 0.0001f)
                {
                    Vector3 acceleration = (velocity - previousVelocity) / dt;
                    if (float.IsNaN(t.LateralG)) t.LateralG = Vector3.Dot(carTransform.right, acceleration) / 9.81f;
                    if (float.IsNaN(t.LongitudinalG)) t.LongitudinalG = Vector3.Dot(carTransform.forward, acceleration) / 9.81f;
                }
                previousVelocity = velocity;
                hasPreviousVelocity = true;
            }
            else
            {
                if (float.IsNaN(t.LateralG)) t.LateralG = 0f;
                if (float.IsNaN(t.LongitudinalG)) t.LongitudinalG = 0f;
            }

            t.SlipAngle = Mathf.Clamp(t.SlipAngle, -70f, 70f);
            if (!t.IsDrifting) t.IsDrifting = Mathf.Abs(t.SlipAngle) > 12f && t.SpeedKmh > 20f;
            return t;
        }

        private Vector3 BuildVibration(Telemetry t, float speed01, float dt)
        {
            float amplitude = Mathf.Lerp(0.002f, 0.006f, speed01 * speed01);
            if (t.OffRoad) amplitude += 0.003f;
            amplitude += impact * 0.01f;
            vibrationClock += dt * Mathf.Lerp(18f, 30f, speed01);
            float x = Mathf.PerlinNoise(vibrationClock, 0.13f) * 2f - 1f;
            float y = Mathf.PerlinNoise(0.37f, vibrationClock * 1.07f) * 2f - 1f;
            float z = Mathf.PerlinNoise(vibrationClock * 0.83f, 0.71f) * 2f - 1f;
            impact = Mathf.MoveTowards(impact, 0f, dt * 2.5f);
            return new Vector3(x, y, z) * amplitude;
        }

        private float ReadStreetLightSweep()
        {
            float distance;
            if (StreetLightDistanceProvider != null)
            {
                distance = Mathf.Max(0f, StreetLightDistanceProvider(carTransform.position));
            }
            else
            {
                // PLACEHOLDER fallback: replace with Track.cs nearest-light distance.
                distance = 8f + 6f * Mathf.Sin(Time.time * 1.7f);
            }
            return Mathf.Clamp01(1f - distance / 22f);
        }

        private void ApplyPose(Pose pose)
        {
            targetCamera.transform.SetPositionAndRotation(pose.Position, pose.Rotation);
            targetCamera.fieldOfView = pose.FieldOfView;
            targetCamera.nearClipPlane = pose.NearClip;
            targetCamera.farClipPlane = pose.FarClip;
        }

        private void UpdateVisibility()
        {
            bool cockpitVisible = activeMode == Mode.Cockpit;
            if (transition < 1f && targetMode == Mode.Cockpit)
                cockpitVisible = transition >= 0.35f || carBounds.Contains(targetCamera.transform.position);
            else if (transition < 1f && activeMode == Mode.Cockpit && targetMode == Mode.Medium)
                cockpitVisible = transition < 0.65f || carBounds.Contains(targetCamera.transform.position);

            cockpitBuilder.SetVisible(cockpitVisible);
            driverArms.SetVisible(cockpitVisible);
            SetBodyCockpit(cockpitVisible);
        }

        private void SetBodyCockpit(bool cockpitVisible)
        {
            if (externalRenderers == null) return;
            for (int i = 0; i < externalRenderers.Length; i++)
            {
                if (externalRenderers[i] == null) continue;
                externalRenderers[i].shadowCastingMode = cockpitVisible
                    ? ShadowCastingMode.ShadowsOnly
                    : originalShadowModes[i];
            }
        }

        public void Toggle()
        {
            SetMode(targetMode == Mode.Medium ? Mode.Cockpit : Mode.Medium);
        }

        public void SetMode(Mode mode)
        {
            if (!initialized || disposed || mode == targetMode) return;
            transitionStart = new Pose
            {
                Position = targetCamera.transform.position,
                Rotation = targetCamera.transform.rotation,
                FieldOfView = targetCamera.fieldOfView,
                NearClip = targetCamera.nearClipPlane,
                FarClip = targetCamera.farClipPlane
            };
            targetMode = mode;
            transition = 0f;
            SaveMode(mode);
        }

        public void SetTelemetry(Telemetry telemetry)
        {
            externalTelemetry = telemetry;
            hasExternalTelemetry = true;
        }

        public void ClearTelemetry()
        {
            hasExternalTelemetry = false;
        }

        public void SetSteerInput(float value)
        {
            manualSteer = Mathf.Clamp(value, -1f, 1f);
            hasManualSteer = true;
        }

        public void AddImpact(float strength01)
        {
            impact = Mathf.Max(impact, Mathf.Clamp01(strength01));
        }

        public void SetPaint(Color color)
        {
            if (cockpitBuilder != null) cockpitBuilder.SetPaint(color);
        }

        private Mode LoadMode()
        {
            int saved = SaveAdapter.Load();
            if (saved == (int)Mode.Medium || saved == (int)Mode.Cockpit)
                return (Mode)saved;
            return defaultMode;
        }

        private void SaveMode(Mode mode)
        {
            SaveAdapter.Save((int)mode);
        }

        public void Dispose()
        {
            if (disposed) return;
            Shutdown();
            if (Application.isPlaying) Destroy(this);
            else DestroyImmediate(this);
        }

        private void OnDestroy()
        {
            if (!disposed) Shutdown();
        }

        private void Shutdown()
        {
            if (disposed) return;
            disposed = true;
            initialized = false;
            SetBodyCockpit(false);
            if (driverArms != null)
            {
                driverArms.Dispose();
                driverArms = null;
            }
            if (cockpitBuilder != null)
            {
                cockpitBuilder.Dispose();
                cockpitBuilder = null;
            }
            if (textures != null)
            {
                textures.Release();
                textures = null;
            }
            externalRenderers = null;
            originalShadowModes = null;
        }

        private static class SaveAdapter
        {
            public static int Load()
            {
                // Integrasi Midnight Rush: save resmi GameSave.Data.cameraMode.
                try { return MidnightRush.GameSave.Data.cameraMode; }
                catch (Exception) { return PlayerPrefs.GetInt(PlayerPrefsKey, 0); }
            }

            public static void Save(int mode)
            {
                try
                {
                    MidnightRush.GameSave.Data.cameraMode = mode;
                    MidnightRush.GameSave.Store();
                }
                catch (Exception) { /* PlayerPrefs tetap ditulis di bawah. */ }
                PlayerPrefs.SetInt(PlayerPrefsKey, mode);
                PlayerPrefs.Save();
            }

            private static Type FindType(string name)
            {
                Type direct = Type.GetType(name + ", Assembly-CSharp");
                if (direct != null) return direct;
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    try
                    {
                        Type type = assemblies[i].GetType(name);
                        if (type != null) return type;
                    }
                    catch (Exception) { }
                }
                return null;
            }

            private static object GetStaticMember(Type type, string name)
            {
                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                FieldInfo field = type.GetField(name, flags);
                if (field != null) return field.GetValue(null);
                PropertyInfo property = type.GetProperty(name, flags);
                return property == null ? null : property.GetValue(null, null);
            }

            private static bool TryReadInt(object target, string name, out int value)
            {
                MemberInfo member = FindMember(target.GetType(), name);
                if (member is FieldInfo field && field.FieldType == typeof(int))
                {
                    value = (int)field.GetValue(target);
                    return true;
                }
                if (member is PropertyInfo property && property.PropertyType == typeof(int) && property.CanRead)
                {
                    value = (int)property.GetValue(target, null);
                    return true;
                }
                value = 0;
                return false;
            }

            private static bool TryWriteInt(object target, string name, int value)
            {
                MemberInfo member = FindMember(target.GetType(), name);
                if (member is FieldInfo field && field.FieldType == typeof(int) && !field.IsInitOnly)
                {
                    field.SetValue(target, value);
                    return true;
                }
                if (member is PropertyInfo property && property.PropertyType == typeof(int) && property.CanWrite)
                {
                    property.SetValue(target, value, null);
                    return true;
                }
                return false;
            }

            private static MemberInfo FindMember(Type type, string name)
            {
                const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                FieldInfo field = type.GetField(name, flags);
                if (field != null) return field;
                return type.GetProperty(name, flags);
            }
        }

        private static class CarTelemetryReader
        {
            private static readonly Dictionary<Type, Dictionary<string, MemberInfo>> Cache = new Dictionary<Type, Dictionary<string, MemberInfo>>();

            public static Rigidbody ReadRigidbody(Component source)
            {
                object value = ReadMember(source, "rb", "Rb", "Rigidbody", "Body");
                return value as Rigidbody;
            }

            public static Telemetry Read(Component source, Rigidbody body)
            {
                Telemetry t = new Telemetry
                {
                    SpeedKmh = float.NaN,
                    SlipAngle = float.NaN,
                    Rpm01 = float.NaN,
                    LateralG = float.NaN,
                    LongitudinalG = float.NaN,
                    Gear = int.MinValue
                };
                if (source == null) return t;

                t.SteerInput = ReadFloat(source, 0f, "SteerInput", "Steer", "Steering", "steerInput");
                t.SpeedKmh = ReadFloat(source, float.NaN, "SpeedKmh", "SpeedKPH", "Kmh", "Speed");
                t.Nitro01 = ReadFloat(source, 0f, "Nitro01", "Nitro", "NitroAmount", "NitroLevel");
                t.NitroActive = ReadBool(source, false, "NitroActive", "IsNitro", "Boosting");
                t.Gear = ReadInt(source, int.MinValue, "Gear", "CurrentGear", "GearIndex");
                t.Rpm01 = ReadFloat(source, float.NaN, "Rpm01", "RPM01", "Engine01", "RpmNormalized");
                t.SlipAngle = ReadFloat(source, float.NaN, "SlipAngle", "DriftAngle");
                t.IsDrifting = ReadBool(source, false, "IsDrifting", "Drifting");
                t.OffRoad = ReadBool(source, false, "IsOffRoad", "OffRoad", "Offroad");
                t.LateralG = ReadFloat(source, float.NaN, "LateralG", "LateralAccelerationG");
                t.LongitudinalG = ReadFloat(source, float.NaN, "LongitudinalG", "LongitudinalAccelerationG");
                return t;
            }

            private static float ReadFloat(object source, float fallback, params string[] names)
            {
                object value = ReadMember(source, names);
                if (value == null) return fallback;
                try { return Convert.ToSingle(value); }
                catch (Exception) { return fallback; }
            }

            private static int ReadInt(object source, int fallback, params string[] names)
            {
                object value = ReadMember(source, names);
                if (value == null) return fallback;
                try { return Convert.ToInt32(value); }
                catch (Exception) { return fallback; }
            }

            private static bool ReadBool(object source, bool fallback, params string[] names)
            {
                object value = ReadMember(source, names);
                if (value == null) return fallback;
                if (value is bool b) return b;
                try { return Convert.ToSingle(value) > 0.5f; }
                catch (Exception) { return fallback; }
            }

            private static object ReadMember(object source, params string[] names)
            {
                if (source == null) return null;
                Type type = source.GetType();
                if (!Cache.TryGetValue(type, out Dictionary<string, MemberInfo> members))
                {
                    members = new Dictionary<string, MemberInfo>();
                    Cache.Add(type, members);
                }
                for (int i = 0; i < names.Length; i++)
                {
                    if (!members.TryGetValue(names[i], out MemberInfo member))
                    {
                        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                        member = (MemberInfo)type.GetField(names[i], flags) ?? type.GetProperty(names[i], flags);
                        members[names[i]] = member;
                    }
                    if (member is FieldInfo field) return field.GetValue(source);
                    if (member is PropertyInfo property && property.CanRead) return property.GetValue(source, null);
                }
                return null;
            }
        }
    }
}
