// =============================================================================
//  Mobil Baru: sambungan Bootstrap (partial, folder sendiri).
//  SUDAH disambung: dipanggil di Bootstrap.Awake() sesudah SiapkanPengembangan11().
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        void SiapkanMobilBaru()
        {
            Debug.Log("[MR_MOBILBARU] katalog " + MRMobilBaruData.Jumlah +
                      " mobil baru, indeks global " + MRMobilBaruRegistrasi.IndeksAwal +
                      ".." + (MRMobilBaruRegistrasi.TotalMobilRencana - 1));
            MRMobilBaruValidasi.LogStatusSemua();
        }
    }
}
