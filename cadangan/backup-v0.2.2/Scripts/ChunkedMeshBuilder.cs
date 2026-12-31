// Midnight Rush - ChunkedMeshBuilder.cs
// Masalah di Track.cs: seluruh aspal / gedung / lampu digabung jadi SATU mesh per material.
// Bagus untuk draw call, tapi bounds-nya selebar kota -> frustum culling tidak pernah membuang
// apa pun, GPU menggambar seluruh kota tiap frame (termasuk yang di belakang kamera).
// Solusi: tetap digabung, tapi dipotong per ~120 m jalan. Draw call naik sedikit (SRP Batcher
// murah untuk material sama), segitiga yang dirender turun ~50-70%.
//
// Cara pasang di TrackBuilder.Build (visual saja, gameplay tidak berubah):
//   var road = new ChunkedMeshBuilder(sp);          // ganti: new MeshBuilder()
//   road.At(sp.CumLen[i]).Quad(...);                 // ganti: road.Quad(...)
//   facade[fi].At(s).Box(...);                       // gedung pakai jarak s dari loop-nya
//   road.Build("Aspal", mat, root.transform, shadow: false);   // sama seperti sebelumnya
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public class ChunkedMeshBuilder
    {
        readonly float chunkLen;
        readonly int chunkCount;
        readonly Dictionary<int, MeshBuilder> chunks = new Dictionary<int, MeshBuilder>();

        public ChunkedMeshBuilder(Spline sp, float chunkLen = 120f)
        {
            this.chunkLen = chunkLen;
            chunkCount = Mathf.Max(1, Mathf.CeilToInt(sp.Length / chunkLen));
        }

        public MeshBuilder At(float s)
        {
            int k = Mathf.FloorToInt(s / chunkLen);
            k = ((k % chunkCount) + chunkCount) % chunkCount;
            if (!chunks.TryGetValue(k, out var mb)) chunks[k] = mb = new MeshBuilder();
            return mb;
        }

        public void Build(string name, Material mat, Transform parent, bool shadow = true)
        {
            foreach (var kv in chunks)
                if (kv.Value.V.Count > 0)
                    kv.Value.Build(name + "_" + kv.Key, mat, parent, shadow);
        }
    }
}
