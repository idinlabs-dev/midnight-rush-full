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
            // MRMobilSportValidasi.LogStatusSemua(); // Tahap 1 blank hitam 1 Jan 2027: validasi memuat semua GLB HD di Awake, dimatikan.
        }
    }
}
