// =============================================================================
//  Mobil Sport: sambungan Bootstrap (partial, folder sendiri).
//  SUDAH disambung: dipanggil di Bootstrap.Awake() sesudah SiapkanMobilBaru().
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        void SiapkanMobilSport()
        {
            Debug.Log("[MR_MOBILSPORT] katalog " + MRMobilSportData.Jumlah +
                      " mobil sport, indeks global " + MRMobilSportRegistrasi.IndeksAwal +
                      ".." + (MRMobilSportRegistrasi.TotalMobilRencana - 1));
            MRMobilSportValidasi.LogStatusSemua();
        }
    }
}
