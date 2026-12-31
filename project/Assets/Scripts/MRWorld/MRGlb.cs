// Pemuat GLB minimal untuk model MRWorld (file .glb.bytes -> TextAsset).
// Tidak bergantung importer glTF apa pun, dan mesh tetap bisa digabung saat runtime.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace MidnightRush.World
{
    public class MRPart
    {
        public string material;
        public Vector3[] v, n;
        public Vector2[] uv;
        public int[] t;
    }

    public static class MRGlb
    {
        [Serializable] class Root { public Node[] nodes; public MeshDef[] meshes; public Mat[] materials; public Accessor[] accessors; public View[] bufferViews; }
        [Serializable] class Node { public string name; public int mesh = -1; }
        [Serializable] class MeshDef { public Prim[] primitives; }
        [Serializable] class Prim { public Attr attributes; public int indices; public int material; }
        [Serializable] class Attr { public int POSITION; public int NORMAL; public int TEXCOORD_0; }
        [Serializable] class Mat { public string name; }
        [Serializable] class Accessor { public int bufferView; public int byteOffset; public int componentType; public int count; }
        [Serializable] class View { public int byteOffset; public int byteStride; }

        // nama node -> bagian per material
        public static Dictionary<string, List<MRPart>> Load(byte[] d)
        {
            int jsonLen = BitConverter.ToInt32(d, 12);
            var g = JsonUtility.FromJson<Root>(Encoding.UTF8.GetString(d, 20, jsonLen));
            int bin = 20 + jsonLen + 8;
            var result = new Dictionary<string, List<MRPart>>();
            foreach (var node in g.nodes)
            {
                if (node.mesh < 0) continue;
                var parts = new List<MRPart>();
                foreach (var p in g.meshes[node.mesh].primitives)
                {
                    var pos = ReadVec(d, bin, g, p.attributes.POSITION, 3);
                    var nor = ReadVec(d, bin, g, p.attributes.NORMAL, 3);
                    var tex = ReadVec(d, bin, g, p.attributes.TEXCOORD_0, 2);
                    int count = g.accessors[p.attributes.POSITION].count;
                    var part = new MRPart { material = g.materials[p.material].name, v = new Vector3[count], n = new Vector3[count], uv = new Vector2[count] };
                    for (int i = 0; i < count; i++)
                    {
                        // glTF (kanan) -> Unity (kiri): cermin sumbu Z
                        part.v[i] = new Vector3(pos[i * 3], pos[i * 3 + 1], -pos[i * 3 + 2]);
                        part.n[i] = new Vector3(nor[i * 3], nor[i * 3 + 1], -nor[i * 3 + 2]);
                        part.uv[i] = new Vector2(tex[i * 2], 1f - tex[i * 2 + 1]);
                    }
                    var a = g.accessors[p.indices];
                    int off = bin + g.bufferViews[a.bufferView].byteOffset + a.byteOffset;
                    part.t = new int[a.count];
                    for (int i = 0; i < a.count; i++)
                        part.t[i] = a.componentType == 5125 ? (int)BitConverter.ToUInt32(d, off + i * 4)
                                  : a.componentType == 5123 ? BitConverter.ToUInt16(d, off + i * 2) : d[off + i];
                    for (int i = 0; i + 2 < a.count; i += 3) { int s = part.t[i + 1]; part.t[i + 1] = part.t[i + 2]; part.t[i + 2] = s; }
                    parts.Add(part);
                }
                result[node.name] = parts;
            }
            return result;
        }

        static float[] ReadVec(byte[] d, int bin, Root g, int accessor, int width)
        {
            var a = g.accessors[accessor];
            var view = g.bufferViews[a.bufferView];
            int stride = view.byteStride > 0 ? view.byteStride : width * 4;
            int off = bin + view.byteOffset + a.byteOffset;
            var f = new float[a.count * width];
            for (int i = 0; i < a.count; i++)
                for (int k = 0; k < width; k++)
                    f[i * width + k] = BitConverter.ToSingle(d, off + i * stride + k * 4);
            return f;
        }
    }
}
