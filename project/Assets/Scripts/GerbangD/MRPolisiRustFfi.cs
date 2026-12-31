// =============================================================================
//  Gerbang D (D2-Rust): batas FFI Rust OPSIONAL (mati default)
//  Roadmap: catatan Rust roadmap, README §6
//  STUB pengembangan 7 — kerangka + TODO bernomor, isi dikembangkan pemilik.
//  Basis nyata: Gerbang C selesai (Heat 1, Raja #15, save v3 bool[15]).
// =============================================================================
// =============================================================================
//  OPSIONAL — hanya diaktifkan bila pemilik memutuskan jalur Rust dan
//  bottleneck koordinasi polisi terbukti di HP (README §6). Tanpa simbol
//  MR_RUST_POLISI file ini tidak mengimpor apa pun dan game murni C#.
//
//  Jalur: crate Rust -> cdylib arm64 -> libmr_polisi.so di
//  Assets/Plugins/Android/arm64-v8a/ -> DllImport dari C#.
//  Kontrak sempit: C# kirim array posisi unit+pemain per tick, Rust balas
//  target (s, lat) per unit. Fisika/render/save tetap C#/Unity.
// =============================================================================
#if MR_RUST_POLISI
using System.Runtime.InteropServices;

namespace MidnightRush
{
    public static class MRPolisiRustFfi
    {
        [DllImport("mr_polisi")]
        static extern int mr_polisi_tick(
            float[] unitS, float[] unitLat, int jumlahUnit,
            float sPemain, float latPemain, float lajuPemain,
            float[] targetS, float[] targetLat);

        // TODO R.1: bungkus dengan array yang dipakai ulang (tanpa alokasi
        //           per frame), fallback ke MRPolisiKoordinasi C# bila .so
        //           gagal dimuat (DllNotFoundException) — game tidak boleh
        //           crash hanya karena plugin.
        // TODO R.2: crate + build script di luar project Unity, .so hasil
        //           build yang masuk patch; jangan commit target/ Rust.
    }
}
#endif
