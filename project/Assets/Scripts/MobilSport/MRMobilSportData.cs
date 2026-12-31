// =============================================================================
//  Mobil Sport (terpisah dari Pengembangan 11): definisi 28 mobil sport elit bermerek, bentuk seperti aslinya.
//  Data di Resources/MobilSport/mobil-sport.json. GLB final Idin ditaruh di
//  Resources/MobilSport/<id>.glb; selama belum ada, placeholderModelKey
//  (model lama di Resources/Models/) yang dipakai. Lihat README.md.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRMobilSportDef
    {
        public string id;                  // kunci file: Resources/MobilSport/<id>.glb
        public string namaAsliAcuan;       // mobil asli acuan bentuk, mis. "Ferrari F40"
        public string nama;                // nama tampil fiksi di game, mis. "VELOCE QUARANTA"
        public int gelombang;              // 1 = prioritas (koleksi CC-BY sudah ada)
        public string status;              // belum | placeholder | selesai
        public string sumberModel;         // koleksi CC-BY yang ada / bikin baru
        public string lisensiAtribusi;     // lisensi + atribusi wajib bila CC-BY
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
        public int indeksGlobalRencana;    // 14..41 (setelah 9 lama + 5 mobil baru)
        public string catatanBentuk;       // panduan siluet untuk Idin
    }

    [Serializable]
    public class MRMobilSportKatalog
    {
        public MRMobilSportDef[] mobil;
    }

    public static class MRMobilSportData
    {
        static MRMobilSportKatalog katalog;

        public static MRMobilSportKatalog Katalog
        {
            get
            {
                if (katalog == null)
                {
                    var teks = Resources.Load<TextAsset>("MobilSport/mobil-sport");
                    katalog = teks != null
                        ? JsonUtility.FromJson<MRMobilSportKatalog>(teks.text)
                        : new MRMobilSportKatalog { mobil = new MRMobilSportDef[0] };
                    if (katalog.mobil == null) katalog.mobil = new MRMobilSportDef[0];
                }
                return katalog;
            }
        }

        public static int Jumlah => Katalog.mobil.Length;

        public static MRMobilSportDef Cari(string id)
        {
            foreach (var m in Katalog.mobil) if (m.id == id) return m;
            return null;
        }

        public static MRMobilSportDef Pada(int indeksBaru)
        {
            var semua = Katalog.mobil;
            if (semua.Length == 0) return null;
            return semua[Mathf.Clamp(indeksBaru, 0, semua.Length - 1)];
        }
    }
}
