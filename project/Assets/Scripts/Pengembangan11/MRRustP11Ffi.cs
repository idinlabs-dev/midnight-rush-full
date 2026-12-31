// =============================================================================
//  Pengembangan 11: batas Rust (MATI default). Kesimpulan jujur di README:
//  modifikasi/inventaris/stat/tuning adalah logika data kecil, TIDAK butuh
//  Rust. Stub ini hanya penanda pola FFI bila nanti ada bukti frame time HP.
// =============================================================================
#if MR_RUST_P11
using System.Runtime.InteropServices;
#endif

namespace MidnightRush
{
    public static class MRRustP11Ffi
    {
#if MR_RUST_P11
        [DllImport("mr_p11")]
        static extern float mr_p11_pengali_grip_stance(float tinggi, float camber);
#endif
        // Fallback C# wajib ada dan jadi jalur utama.
        public static float PengaliGripStance(float tinggi, float camber)
        {
#if MR_RUST_P11
            return mr_p11_pengali_grip_stance(tinggi, camber);
#else
            return MRStance.PengaliGrip(tinggi, camber);
#endif
        }
    }
}
