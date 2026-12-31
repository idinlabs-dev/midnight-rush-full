// =============================================================================
//  Pengembangan 9: batas FFI Rust OPSIONAL untuk cuaca/traffic padat.
//  Lihat README §6. Mati default: tanpa simbol MR_RUST_CUACA file ini tidak
//  mengimpor apa pun. Ghost/rekor/endgame/cloud/multiplayer tidak butuh Rust.
// =============================================================================
#if MR_RUST_CUACA
using System.Runtime.InteropServices;
#endif

namespace MidnightRush
{
    public static class MRCuacaRustFfi
    {
#if MR_RUST_CUACA
        [DllImport("mr_cuaca")]
        static extern int mr_cuaca_tick(float dt, int unit, System.IntPtr state);
#endif
        public static bool Aktif =>
#if MR_RUST_CUACA
            true;
#else
            false;
#endif
    }
}
