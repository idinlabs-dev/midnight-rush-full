// =============================================================================
//  Mobil Sport: pemeriksa GLB final terhadap spesifikasi README.
//  Dipakai manual saat GLB pertama datang (log saja, tanpa QC gate).
//  Nama node roda WAJIB persis seperti yang dicari CarRig di Car.cs:
//  WheelFrontL, WheelFrontR, WheelRearL, WheelRearR.
// =============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    public static class MRMobilSportValidasi
    {
        public static readonly string[] NodeRodaWajib =
            { "WheelFrontL", "WheelFrontR", "WheelRearL", "WheelRearR" };

        // Kembalikan daftar masalah; kosong = lolos spesifikasi dasar.
        public static List<string> CekPrefab(MRMobilSportDef def, GameObject prefab)
        {
            var masalah = new List<string>();
            if (def == null) { masalah.Add("definisi mobil kosong"); return masalah; }
            if (prefab == null) { masalah.Add(def.id + ": prefab GLB tidak ditemukan"); return masalah; }

            var namaNode = new HashSet<string>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
                namaNode.Add(t.name);
            foreach (var wajib in NodeRodaWajib)
                if (!namaNode.Contains(wajib))
                    masalah.Add(def.id + ": node roda '" + wajib + "' tidak ada (roda tidak akan berputar)");

            // Bounds gabungan: skala meter dan dimensi mendekati target.
            bool pertama = true;
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var r in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (pertama) { bounds = r.bounds; pertama = false; }
                else bounds.Encapsulate(r.bounds);
            }
            if (pertama) { masalah.Add(def.id + ": tidak ada MeshRenderer"); return masalah; }

            var ukuran = bounds.size;
            // Toleransi longgar: yang dicek kesalahan skala kasar (cm vs m).
            if (ukuran.z < def.panjangM * 0.6f || ukuran.z > def.panjangM * 1.6f)
                masalah.Add(def.id + ": panjang bounds " + ukuran.z.ToString("0.00") +
                            " m jauh dari target " + def.panjangM.ToString("0.00") +
                            " m (cek skala meter + hidung sumbu Z)");
            if (ukuran.x < def.lebarM * 0.6f || ukuran.x > def.lebarM * 1.6f)
                masalah.Add(def.id + ": lebar bounds " + ukuran.x.ToString("0.00") +
                            " m jauh dari target " + def.lebarM.ToString("0.00") + " m");
            if (ukuran.y > def.tinggiM * 1.8f)
                masalah.Add(def.id + ": tinggi bounds " + ukuran.y.ToString("0.00") +
                            " m jauh di atas target " + def.tinggiM.ToString("0.00") + " m");
            return masalah;
        }

        public static void LogStatusSemua()
        {
            foreach (var m in MRMobilSportData.Katalog.mobil)
            {
                bool finalAda = MRMobilSportLoader.GlbFinalAda(m);
                Debug.Log("[MR_MOBILSPORT] " + m.nama + " (" + m.kelas + "): " +
                          (finalAda ? "GLB final ada" : "PLACEHOLDER '" + m.placeholderModelKey + "'"));
                if (finalAda)
                {
                    var prefab = Resources.Load<GameObject>("MobilSport/" + m.id);
                    foreach (var masalah in CekPrefab(m, prefab))
                        Debug.LogWarning("[MR_MOBILSPORT] " + masalah);
                }
            }
            foreach (var masalah in MRMobilSportRegistrasi.ValidasiKatalog())
                Debug.LogWarning("[MR_MOBILSPORT] katalog: " + masalah);
        }
    }
}
