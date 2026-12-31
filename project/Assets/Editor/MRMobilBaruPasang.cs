// =============================================================================
//  Pemasang sambungan Mobil Baru (Editor saja).
//  Menu: Midnight Rush > Mobil Baru
//  Mengerjakan titik 1 (Car.cs) dan titik 2 (Bootstrap.Awake) dari
//  docs/PETA-INTEGRASI-MOBIL-BARU.md. Aman dijalankan berulang.
//  File asli dicadangkan ke <project>/Backup_MobilBaru/.
// =============================================================================
#if UNITY_EDITOR
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace MidnightRush
{
    public static class MRMobilBaruPasang
    {
        static readonly Regex BarisPrefab = new Regex(
            @"modelKey\s*!=\s*null\s*\?\s*Resources\.Load<GameObject>\(""Models/""\s*\+\s*modelKey\)\s*:\s*null");

        const string BarisBaru =
            "modelKey != null ? (Resources.Load<GameObject>(\"MobilBaru/\" + modelKey) " +
            "?? Resources.Load<GameObject>(\"Models/\" + modelKey)) : null";

        [MenuItem("Midnight Rush/Mobil Baru/Pasang Sambungan")]
        public static void Pasang()
        {
            bool carOk = false, bootOk = false;
            string sambungan = null;
            foreach (var file in Directory.GetFiles(Application.dataPath, "*.cs", SearchOption.AllDirectories))
            {
                var nama = Path.GetFileName(file);
                if (nama == "MRMobilBaruSambungan.cs") { sambungan = file; continue; }
                if (nama.StartsWith("MRMobilBaru") || nama == "BootstrapMobilBaru.cs") continue;

                var isi = File.ReadAllText(file);
                var baru = isi;

                if (baru.Contains("class CarRig"))
                {
                    if (baru.Contains("\"MobilBaru/\" + modelKey")) carOk = true;
                    else if (BarisPrefab.IsMatch(baru))
                    {
                        baru = BarisPrefab.Replace(baru, m => BarisBaru, 1);
                        carOk = true;
                    }
                }

                if (baru.Contains("SiapkanPengembangan11();"))
                {
                    if (baru.Contains("SiapkanMobilBaru();")) bootOk = true;
                    else
                    {
                        baru = new Regex(@"SiapkanPengembangan11\(\);").Replace(
                            baru, "SiapkanPengembangan11();\n            SiapkanMobilBaru();", 1);
                        bootOk = true;
                    }
                }

                if (baru != isi)
                {
                    var folder = Path.Combine(Application.dataPath, "../Backup_MobilBaru");
                    Directory.CreateDirectory(folder);
                    var cadangan = Path.Combine(folder, nama + ".bak");
                    if (!File.Exists(cadangan)) File.Copy(file, cadangan);
                    File.WriteAllText(file, baru);
                    Debug.Log("[MR_MOBILBARU] disambung: " + nama);
                }
            }

            if (carOk && sambungan != null)
                File.WriteAllText(sambungan, File.ReadAllText(sambungan)
                    .Replace("CarRigTersambung = false", "CarRigTersambung = true"));

            if (!carOk)
                Debug.LogError("[MR_MOBILBARU] baris pemuatan prefab di Car.cs tidak ditemukan; sambung manual (titik 1).");
            if (!bootOk)
                Debug.LogWarning("[MR_MOBILBARU] panggilan SiapkanPengembangan11() tidak ditemukan; " +
                                 "tambahkan SiapkanMobilBaru(); di Bootstrap.Awake() secara manual.");
            AssetDatabase.Refresh();
        }

        [MenuItem("Midnight Rush/Mobil Baru/Cek 5 GLB")]
        public static void Cek()
        {
            MRMobilBaruValidasi.LogStatusSemua();
        }
    }
}
#endif
