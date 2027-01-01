// =============================================================================
//  Pengembangan 9: sambungan polisi/heat/impound DIBUANG TOTAL
//  (perintah Idin 1 Jan 2027). Stub kosong agar pemanggil lama aman:
//  tidak ada pursuit breaker, heat per mobil, atau kontrak sulit.
// =============================================================================
using UnityEngine;
using UnityEngine.UI;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        bool kejaranDicatat = true;
        Text hudSulit;

        void SiapkanKontrakP9() { }
        void BersihkanBreaker() { if (hudSulit != null) hudSulit.text = ""; }
        void UpdatePolisiP9(float dt) { }
        string CatatHasilKejaranP9(bool lolos) => "";
    }
}
