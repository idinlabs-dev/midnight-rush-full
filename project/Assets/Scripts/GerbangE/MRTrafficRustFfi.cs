// =============================================================================
//  Gerbang E (E3-Rust): batas FFI Rust OPSIONAL (mati default)
//  Roadmap: catatan Rust roadmap, README §6
//  STUB pengembangan 8 — kerangka + TODO bernomor, isi dikembangkan pemilik.
// =============================================================================
//  Kandidat Rust terkuat sejauh ini: simulasi traffic multi-distrik (E3) —
//  banyak unit, logika murni (jaga jarak, lajur, berhenti wajar) tanpa
//  Unity. TAPI keputusan tetap: ukur dulu di HP (E3.4). Tanpa simbol
//  MR_RUST_TRAFFIC file ini tidak mengimpor apa pun, game murni C#.
//
//  Jalur: crate Rust -> cdylib arm64 -> libmr_traffic.so di
//  Assets/Plugins/Android/arm64-v8a/ -> DllImport dari C#.
//  Kontrak sempit: C# kirim array state traffic + pemain per tick,
//  Rust balas kecepatan/lajur target per unit. Render/fisika mobil/
//  save/UI tetap C#/Unity. Fallback wajib ke MRTrafficLogika C#.
// =============================================================================
#if MR_RUST_TRAFFIC
using System.Runtime.InteropServices;

namespace MidnightRush
{
    public static class MRTrafficRustFfi
    {
        [DllImport("mr_traffic")]
        static extern int mr_traffic_tick(
            float[] unitS, float[] unitSpeed, float[] unitLane, int jumlahUnit,
            float sPemain, float latPemain, float panjangSpline,
            float[] targetSpeed, float[] targetLane);

        // TODO R.1: array dipakai ulang (tanpa alokasi per frame);
        //           fallback MRTrafficLogika C# bila .so gagal dimuat
        //           (DllNotFoundException) — game tidak boleh crash.
        // TODO R.2: crate + build script di luar project Unity; hanya
        //           .so hasil build yang masuk patch, jangan commit
        //           target/ Rust. Sertakan cara build ulang di laporan.
    }
}
#endif
