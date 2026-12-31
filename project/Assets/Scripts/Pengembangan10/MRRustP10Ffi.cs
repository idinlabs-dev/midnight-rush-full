// =============================================================================
//  Pengembangan 10 (G9): batas FFI Rust P10 — mati default.
//  Kandidat Rust hanya bila G3 membuktikan bottleneck frame time di HP
//  (cuaca+traffic+Heat 3+ghost). Belum ada angka HP, jadi tidak ada crate.
//  Jalur bila terbukti: crate -> libmr_p10.so arm64 -> FFI kontrak sempit,
//  fallback C# wajib. Tanpa simbol MR_RUST_P10 tidak mengimpor apa pun.
// =============================================================================
#if MR_RUST_P10
using System.Runtime.InteropServices;
#endif

namespace MidnightRush
{
    public static class MRRustP10Ffi
    {
        public const int SampelMinimum = 3;

        public static bool Aktif =>
#if MR_RUST_P10
            true;
#else
            false;
#endif

        // true hanya bila skenario terberat sudah diukur cukup dan gagal target.
        // Masih perlu profiler untuk memastikan penyebabnya CPU, bukan GPU.
        public static bool LayakDikaji(int sampelTerberat, float fpsRata) =>
            sampelTerberat >= SampelMinimum && !MRUkurPerforma.Lulus(fpsRata);
    }
}
