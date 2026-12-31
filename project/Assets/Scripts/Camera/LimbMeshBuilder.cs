using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush.CameraSystem
{
    /// <summary>
    /// Builds a complete low-cost skinned sleeve/glove mesh without external assets.
    /// The canonical arm points along +Z; DriverArms supplies the runtime IK pose.
    /// </summary>
    public static class LimbMeshBuilder
    {
        public sealed class FingerRig
        {
            public Transform[] Joints;
            public int[] BoneIndices;
            public Vector3[] LocalPositions;
            public Vector3 CurlAxis = Vector3.right;
            public float BaseCurl = 18f;
        }

        public sealed class ArmRig
        {
            public GameObject Root;
            public SkinnedMeshRenderer Renderer;
            public Mesh Mesh;
            public Transform[] Bones;
            public Transform Shoulder;
            public Transform Elbow;
            public Transform ForeTwist;
            public Transform Wrist;
            public FingerRig[] Fingers;
            public float UpperLength = 0.30f;
            public float LowerLength = 0.27f;
            public Vector3 ShoulderLocal;
            public bool Imported;
        }

        public static ArmRig Build(Transform parent, bool left, CockpitTextures textures, CameraRig.QualityTier tier)
        {
            const float upperLength = 0.30f;
            const float lowerLength = 0.27f;
            const float wristZ = upperLength + lowerLength;
            int radial = tier == CameraRig.QualityTier.Low ? 14 : 20;
            int rings = 28;

            GameObject root = new GameObject(left ? "DriverArm_L" : "DriverArm_R");
            root.transform.SetParent(parent, false);
            root.layer = 8;

            Material jacket = textures.CreateLit(textures.JacketAlbedo, textures.JacketNormal, Color.white, 0f, 0.25f, new Color(0f, 0.04f, 0.05f), 0.6f);
            Material glove = textures.CreateLit(textures.GloveAlbedo, textures.GloveNormal, Color.white, 0.05f, 0.30f, Color.black);

            List<Vector3> vertices = new List<Vector3>(1800);
            List<Vector2> uv = new List<Vector2>(1800);
            List<Color> colors = new List<Color>(1800);
            List<BoneWeight> weights = new List<BoneWeight>(1800);
            List<int> sleeveTriangles = new List<int>(3600);
            List<int> gloveTriangles = new List<int>(2400);
            List<Transform> bones = new List<Transform>();
            List<FingerRig> fingers = new List<FingerRig>();

            Transform shoulder = CreateBone("Shoulder", root.transform, new Vector3(0f, 0f, 0f), bones);
            Transform elbow = CreateBone("Elbow", root.transform, new Vector3(0f, 0f, upperLength), bones);
            Transform foreTwist = CreateBone("ForeTwist", root.transform, new Vector3(0f, 0f, upperLength + 0.08f), bones);
            Transform wrist = CreateBone("Wrist", root.transform, new Vector3(0f, 0f, wristZ), bones);

            AddSleeve(vertices, uv, colors, weights, sleeveTriangles, radial, rings, upperLength, lowerLength);
            AddCuff(vertices, uv, colors, weights, sleeveTriangles, radial, wristZ);
            AddPalm(vertices, uv, colors, weights, gloveTriangles, wristZ);
            AddVelcroStrap(vertices, uv, colors, weights, gloveTriangles, wristZ);

            for (int finger = 0; finger < 4; finger++)
            {
                float x = (finger - 1.5f) * 0.026f;
                Vector3 basePosition = new Vector3(x, 0f, wristZ + 0.115f);
                AddFinger(root.transform, bones, fingers, vertices, uv, colors, weights, gloveTriangles,
                    "Finger_" + finger, basePosition, Vector3.forward, new[] { 0.034f, 0.029f, 0.024f }, 0.011f, Vector3.right, wristZ);
            }

            Vector3 thumbBase = new Vector3(left ? 0.055f : -0.055f, 0.025f, wristZ + 0.055f);
            Vector3 thumbDirection = new Vector3(left ? -0.25f : 0.25f, 0.2f, 0.95f).normalized;
            AddFinger(root.transform, bones, fingers, vertices, uv, colors, weights, gloveTriangles,
                "Thumb", thumbBase, thumbDirection, new[] { 0.030f, 0.026f, 0.022f }, 0.013f, Vector3.up, wristZ);

            Mesh mesh = new Mesh { name = left ? "MR_DriverArm_L_Skinned" : "MR_DriverArm_R_Skinned" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.colors = colors.ToArray();
            mesh.boneWeights = weights.ToArray();
            mesh.subMeshCount = 2;
            mesh.SetTriangles(sleeveTriangles, 0);
            mesh.SetTriangles(gloveTriangles, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Matrix4x4[] bindposes = new Matrix4x4[bones.Count];
            for (int i = 0; i < bones.Count; i++) bindposes[i] = bones[i].worldToLocalMatrix * root.transform.localToWorldMatrix;
            mesh.bindposes = bindposes;

            SkinnedMeshRenderer renderer = root.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = mesh;
            renderer.bones = bones.ToArray();
            renderer.rootBone = shoulder;
            renderer.sharedMaterials = new[] { jacket, glove };
            renderer.updateWhenOffscreen = false;
            renderer.localBounds = new Bounds(new Vector3(0f, 0f, 0.34f), new Vector3(0.65f, 0.55f, 1.05f));

            ArmRig rig = new ArmRig
            {
                Root = root,
                Renderer = renderer,
                Mesh = mesh,
                Bones = bones.ToArray(),
                Shoulder = shoulder,
                Elbow = elbow,
                ForeTwist = foreTwist,
                Wrist = wrist,
                Fingers = fingers.ToArray(),
                UpperLength = upperLength,
                LowerLength = lowerLength,
                Imported = false
            };
            SetLayerRecursively(root, 8);
            return rig;
        }

        private static Transform CreateBone(string name, Transform parent, Vector3 position, List<Transform> bones)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            bones.Add(obj.transform);
            return obj.transform;
        }

        private static void AddSleeve(
            List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights,
            List<int> triangles, int radial, int rings, float upperLength, float lowerLength)
        {
            float length = upperLength + lowerLength;
            for (int ring = 0; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                float z = t * length;
                float radius = t < 0.52f
                    ? Mathf.Lerp(0.058f, 0.046f, t / 0.52f)
                    : Mathf.Lerp(0.046f, 0.040f, (t - 0.52f) / 0.48f);
                float elbowFold = Mathf.Exp(-Mathf.Pow((t - 0.52f) / 0.15f, 2f)) * Mathf.Sin(t * Mathf.PI * 8f) * 0.0035f;
                for (int j = 0; j <= radial; j++)
                {
                    float a = j / (float)radial * Mathf.PI * 2f;
                    float r = radius + elbowFold;
                    Vector3 p = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.82f, z + elbowFold * 0.25f);
                    float ao = Mathf.Lerp(1f, 0.72f, Mathf.Exp(-Mathf.Pow((t - 0.52f) / 0.13f, 2f)));
                    AddVertex(vertices, uv, colors, weights, p, new Vector2(j / (float)radial, t), new Color(ao, ao, ao, 1f), SleeveWeight(t));
                }
            }
            for (int ring = 0; ring < rings; ring++)
            for (int j = 0; j < radial; j++)
            {
                int a = ring * (radial + 1) + j;
                int b = a + radial + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            }
        }

        private static BoneWeight SleeveWeight(float t)
        {
            BoneWeight weight = new BoneWeight();
            if (t < 0.52f)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / 0.52f);
                weight.boneIndex0 = 0; weight.weight0 = 1f - blend;
                weight.boneIndex1 = 1; weight.weight1 = blend;
            }
            else
            {
                float blend = Mathf.SmoothStep(0f, 1f, (t - 0.52f) / 0.48f);
                weight.boneIndex0 = 1; weight.weight0 = 1f - blend;
                weight.boneIndex1 = 2; weight.weight1 = blend * 0.65f;
                weight.boneIndex2 = 3; weight.weight2 = blend * 0.35f;
            }
            return weight;
        }

        private static void AddCuff(List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights, List<int> triangles, int radial, float wristZ)
        {
            int start = vertices.Count;
            for (int ring = 0; ring < 2; ring++)
            for (int j = 0; j <= radial; j++)
            {
                float a = j / (float)radial * Mathf.PI * 2f;
                float z = wristZ - 0.027f + ring * 0.035f;
                AddVertex(vertices, uv, colors, weights, new Vector3(Mathf.Cos(a) * 0.047f, Mathf.Sin(a) * 0.039f, z), new Vector2(j / (float)radial, ring), new Color(0.62f, 0.68f, 0.7f, 1f), SingleBone(3));
            }
            for (int j = 0; j < radial; j++)
            {
                int a = start + j;
                int b = a + radial + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            }
        }

        private static void AddPalm(List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights, List<int> triangles, float wristZ)
        {
            AddEllipsoid(vertices, uv, colors, weights, triangles, new Vector3(0f, 0f, wristZ + 0.065f), new Vector3(0.065f, 0.045f, 0.075f), 12, 8, 3, 0.82f);
        }

        private static void AddVelcroStrap(List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights, List<int> triangles, float wristZ)
        {
            AddWeightedBox(vertices, uv, colors, weights, triangles, new Vector3(0f, 0f, wristZ - 0.018f), new Vector3(0.095f, 0.075f, 0.022f), 3, new Color(0.38f, 0.48f, 0.5f, 1f));
        }

        private static void AddFinger(
            Transform root, List<Transform> bones, List<FingerRig> fingers,
            List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights, List<int> triangles,
            string name, Vector3 basePosition, Vector3 direction, float[] lengths, float radius, Vector3 curlAxis, float wristZ)
        {
            FingerRig finger = new FingerRig
            {
                Joints = new Transform[3],
                BoneIndices = new int[3],
                LocalPositions = new Vector3[3],
                CurlAxis = curlAxis,
                BaseCurl = name == "Thumb" ? 12f : 20f
            };
            Vector3 cursor = basePosition;
            for (int segment = 0; segment < 3; segment++)
            {
                Transform joint = CreateBone(name + "_" + segment, root, cursor, bones);
                finger.Joints[segment] = joint;
                finger.BoneIndices[segment] = bones.Count - 1;
                finger.LocalPositions[segment] = cursor - new Vector3(0f, 0f, wristZ);
                AddCapsule(vertices, uv, colors, weights, triangles, cursor, direction, lengths[segment], radius * (1f - segment * 0.12f), 8, 4, finger.BoneIndices[segment], 0.68f);
                cursor += direction * lengths[segment];
            }
            fingers.Add(finger);
        }

        private static void AddCapsule(
            List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights, List<int> triangles,
            Vector3 start, Vector3 direction, float length, float radius, int radial, int rings, int boneIndex, float ao)
        {
            int startIndex = vertices.Count;
            Vector3 side = Vector3.Cross(direction, Vector3.up).normalized;
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            Vector3 up = Vector3.Cross(side, direction).normalized;
            for (int ring = 0; ring <= rings; ring++)
            {
                float t = ring / (float)rings;
                float cap = Mathf.Sin(t * Mathf.PI) * 0.18f + 0.82f;
                for (int j = 0; j <= radial; j++)
                {
                    float a = j / (float)radial * Mathf.PI * 2f;
                    Vector3 p = start + direction * (t * length) + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * radius * cap;
                    AddVertex(vertices, uv, colors, weights, p, new Vector2(j / (float)radial, t), new Color(ao, ao, ao, 1f), SingleBone(boneIndex));
                }
            }
            for (int ring = 0; ring < rings; ring++)
            for (int j = 0; j < radial; j++)
            {
                int a = startIndex + ring * (radial + 1) + j;
                int b = a + radial + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            }
        }

        private static void AddEllipsoid(
            List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights, List<int> triangles,
            Vector3 center, Vector3 scale, int segments, int rings, int boneIndex, float ao)
        {
            int start = vertices.Count;
            for (int y = 0; y <= rings; y++)
            {
                float v = y / (float)rings;
                float phi = v * Mathf.PI;
                for (int x = 0; x <= segments; x++)
                {
                    float u = x / (float)segments;
                    float theta = u * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta) * scale.x, Mathf.Cos(phi) * scale.y, Mathf.Sin(phi) * Mathf.Sin(theta) * scale.z) + center;
                    AddVertex(vertices, uv, colors, weights, p, new Vector2(u, v), new Color(ao, ao, ao, 1f), SingleBone(boneIndex));
                }
            }
            for (int y = 0; y < rings; y++)
            for (int x = 0; x < segments; x++)
            {
                int a = start + y * (segments + 1) + x;
                int b = a + segments + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(a + 1);
                triangles.Add(a + 1); triangles.Add(b); triangles.Add(b + 1);
            }
        }

        private static void AddWeightedBox(
            List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights, List<int> triangles,
            Vector3 center, Vector3 size, int boneIndex, Color color)
        {
            Vector3 h = size * 0.5f;
            int start = vertices.Count;
            Vector3[] corners =
            {
                new Vector3(-h.x,-h.y,-h.z), new Vector3(h.x,-h.y,-h.z), new Vector3(h.x,h.y,-h.z), new Vector3(-h.x,h.y,-h.z),
                new Vector3(-h.x,-h.y,h.z), new Vector3(h.x,-h.y,h.z), new Vector3(h.x,h.y,h.z), new Vector3(-h.x,h.y,h.z)
            };
            for (int i = 0; i < corners.Length; i++) AddVertex(vertices, uv, colors, weights, corners[i] + center, Vector2.zero, color, SingleBone(boneIndex));
            int[] faces = { 0,1,2,0,2,3, 4,6,5,4,7,6, 0,4,5,0,5,1, 3,2,6,3,6,7, 1,5,6,1,6,2, 0,3,7,0,7,4 };
            for (int i = 0; i < faces.Length; i++) triangles.Add(start + faces[i]);
        }

        private static BoneWeight SingleBone(int index)
        {
            return new BoneWeight { boneIndex0 = index, weight0 = 1f };
        }

        private static void AddVertex(
            List<Vector3> vertices, List<Vector2> uv, List<Color> colors, List<BoneWeight> weights,
            Vector3 position, Vector2 textureCoordinate, Color color, BoneWeight weight)
        {
            vertices.Add(position);
            uv.Add(textureCoordinate);
            colors.Add(color);
            weights.Add(weight);
        }

        private static void SetLayerRecursively(GameObject obj, int layer)
        {
            obj.layer = layer;
            for (int i = 0; i < obj.transform.childCount; i++) SetLayerRecursively(obj.transform.GetChild(i).gameObject, layer);
        }
    }
}
