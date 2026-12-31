// =============================================================================
//  Mobil Baru (terpisah dari Pengembangan 11): definisi 5 mobil buatan Idin.
//  Data di Resources/MobilBaru/mobil-baru.json. GLB final Idin ditaruh di
//  Resources/MobilBaru/<id>.glb; selama belum ada, placeholderModelKey
//  (model lama di Resources/Models/) yang dipakai. Lihat README.md.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRMobilBaruDef
    {
        public string id;                  // kunci file: Resources/MobilBaru/<id>.glb
        public string nama;                // nama tampil fiksi, mis. "KENCANA SAGA"
        public string kelas;               // Street Tuner | Muscle V8 | Hypercar | Rally AWD | Drift Spec
        public string sub;                 // keterangan singkat Bahasa Indonesia
        public string placeholderModelKey; // CarModelKeys lama, dipakai selama GLB Idin belum ada
        public int hargaKoin;
        public bool terbukaAwal;           // tahap pengembangan: semua true (unlock)
        public int warnaBawaan;            // indeks Palette.Paints
        public float maxSpeedMs;           // m/s, sekelas Bootstrap.CarStats[i,0]
        public float akselerasi;           // sekelas Bootstrap.CarStats[i,1]
        public int grip;                   // 0..100 tampilan stat
        public int drift;                  // 0..100
        public int rem;                    // 0..100
        public int nitro;                  // 0..100
        public float panjangM;             // dimensi target GLB (meter)
        public float lebarM;
        public float tinggiM;
        public float wheelbaseM;
        public float groundClearanceM;
        public int prioritas;              // urutan bikin GLB: 1 = pertama
        public string catatanBentuk;       // panduan siluet untuk Idin
    }

    [Serializable]
    public class MRMobilBaruKatalog
    {
        public MRMobilBaruDef[] mobil;
    }

    public static class MRMobilBaruData
    {
        static MRMobilBaruKatalog katalog;

        public static MRMobilBaruKatalog Katalog
        {
            get
            {
                if (katalog == null)
                {
                    var teks = Resources.Load<TextAsset>("MobilBaru/mobil-baru");
                    katalog = teks != null
                        ? JsonUtility.FromJson<MRMobilBaruKatalog>(teks.text)
                        : new MRMobilBaruKatalog { mobil = new MRMobilBaruDef[0] };
                    if (katalog.mobil == null) katalog.mobil = new MRMobilBaruDef[0];
                }
                return katalog;
            }
        }

        public static int Jumlah => Katalog.mobil.Length;

        public static MRMobilBaruDef Cari(string id)
        {
            foreach (var m in Katalog.mobil) if (m.id == id) return m;
            return null;
        }

        public static MRMobilBaruDef Pada(int indeksBaru)
        {
            var semua = Katalog.mobil;
            if (semua.Length == 0) return null;
            return semua[Mathf.Clamp(indeksBaru, 0, semua.Length - 1)];
        }
    }
}
