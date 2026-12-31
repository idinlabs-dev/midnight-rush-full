// Menu Unity: Midnight Rush > Mobil Sport > Cek 28 GLB (log saja).
#if UNITY_EDITOR
using UnityEditor;

namespace MidnightRush
{
    public static class MRMobilSportCek
    {
        [MenuItem("Midnight Rush/Mobil Sport/Cek 28 GLB")]
        public static void Cek() => MRMobilSportValidasi.LogStatusSemua();
    }
}
#endif
