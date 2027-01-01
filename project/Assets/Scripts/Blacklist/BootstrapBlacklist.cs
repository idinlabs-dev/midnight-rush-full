// =============================================================================
//  Blacklist: sambungan performa Raja / lawan ke game, kesiapan mobil pemain.
//  Patch Blacklist Idin 1 Jan 2027 digabung manual ke kondisi lokal:
//  - Urutan duel persis 15,14,13,...,2,1. Mr. Idin THE DRAGON = Raja #1
//    terkuat level dewa dan TERAKHIR diduel, pembuka Dragon March.
//    Tabel rasio menang tidak digeser: #15 Raka 91% turun berurutan
//    sampai #1 Mr. Idin 1%.
//  - Performa mobil Raja dihitung dari sistem kelas lokal (MRKelasMobil,
//    16 mobil aktif), bukan CarStats lama, supaya stok->maksimum per mobil
//    konsisten dengan Garasi/Showroom/fisika pemain.
//  - Bounty/polisi sudah dibuang, tidak dihidupkan lagi di sini.
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    // Aturan Idin 1 Jan 2027: mobil raja Blacklist TIDAK bisa dibeli.
    // Terkunci dari beli/pakai sampai rajanya dikalahkan, sesudah itu
    // terbuka permanen. Satu mobil unik per raja; KENCANA SAGA (9) mobil
    // awal pemain, bukan mobil raja. Urutan array: rank 1..15.
    public static class MRMobilRaja
    {
        public static readonly int[] MobilPerRank =
        {
            42, // #1 Mr. Idin THE DRAGON — DRAGON MARCH (menang pemain 1%)
            39, // #2 Rara — ARJUNA JESKO (5%)
            19, // #3 Dewa — ALSACE CHIRON (9%)
            41, // #4 Laras — ALBION VALKYRIE (15%)
            40, // #5 Yoga — VELOCE HUAYRA (21%)
            34, // #6 Kirana — STUTTGART AMG ONE (30%)
            26, // #7 Fajar — TORO REVUELTO (36%)
            16, // #8 Nadia — ALBION SENNA (43%)
            21, // #9 Galih — VELOCE SF90 (51%)
            20, // #10 Putri — TORO STO (55%)
            11, // #11 Rian — ARJUNA HYPER (63%)
            22, // #12 Bimo — STUTTGART GT3 RS (71%)
            10, // #13 Sinta — BANTENG V8 (78%)
            12, // #14 Dimas — RIMBA RALLY (84%)
            13, // #15 Raka — SENJA DRIFT (91%)
        };

        public static int RankUntukMobil(int car)
        {
            for (int i = 0; i < MobilPerRank.Length; i++)
                if (MobilPerRank[i] == car) return i + 1;
            return 0;
        }

        public static bool Terkalahkan(SaveData d, int rank)
        {
            if (d == null) return false;
            if (rank == MRRajaIdin.Rank) return d.idinTerkalahkan;
            return d.rajaTerkalahkan != null && rank >= 1 && rank <= d.rajaTerkalahkan.Length
                && d.rajaTerkalahkan[rank - 1];
        }

        // true hanya untuk mobil raja yang rajanya sudah kalah
        public static bool Terbuka(SaveData d, int car)
        {
            int rank = RankUntukMobil(car);
            return rank > 0 && Terkalahkan(d, rank);
        }

        // unlockedCars selalu mengikuti progres raja. Save lama aman:
        // koin/upgrade/cat tidak disentuh, mobil raja yang belum kalah
        // terkunci lagi, yang sudah kalah tetap terbuka permanen.
        public static void Sinkron(SaveData d)
        {
            if (d == null || d.unlockedCars == null) return;
            for (int i = 0; i < d.unlockedCars.Length; i++)
                d.unlockedCars[i] = i == 9 || Terbuka(d, i);   // Kencana Saga = mobil awal
        }

        public static string PesanKunci(int car)
        {
            int rank = RankUntukMobil(car);
            if (rank == MRRajaIdin.Rank)
                return "DRAGON MARCH tidak dijual. Kalahkan Mr. Idin THE DRAGON di Blacklist.";
            return rank > 0
                ? $"{Bootstrap.CarNames[car]} tidak dijual. Kalahkan Raja #{rank} di Blacklist."
                : "";
        }
    }

    public static class MRSpekMobil
    {
        // Raja #1 terkuat yang terakhir diduel; mengalahkan dia membuka Dragon March.
        public const int RankTerakhir = MRRajaIdin.Rank;   // 1

        // mobil Raja: stat kelas + tingkat upgrade di data rival (0 Stok..3 Balap)
        public static MRProfilBalap Raja(MRRajaData r, int car)
        {
            var p = new CarPhysics { MaxSpeed = Bootstrap.CarStats[car, 0], Accel = Bootstrap.CarStats[car, 1] };
            var def = MRKelasMobil.Cari(Bootstrap.CarModelKeys[car]);
            if (def != null)
            {
                MRKelasMobil.Terapkan(p, def, new MRKelasPasang
                {
                    mesin = Mathf.Clamp(r.lvMesin, 0, 3), turbo = Mathf.Clamp(r.lvTurbo, 0, 3),
                    ban = Mathf.Clamp(r.lvBan, 0, 3), rem = Mathf.Clamp(r.lvRem, 0, 3),
                    nitro = Mathf.Clamp(r.lvNitro, 0, 3), stance = 1f,
                }, false);
            }
            else
            {
                var u = MREkonomi.Katalog.upgrade;
                var t = MRTuning.Katalog.turboTransmisi;
                int turbo = Mathf.Clamp(r.lvTurbo, 0, 3);
                p.MaxSpeed *= MRUpgrade.Pengali(u.mesin.pengaliTopSpeed, r.lvMesin)
                    * t.pengaliRentangKecepatan[turbo];
                p.Accel *= MRUpgrade.Pengali(u.mesin.pengaliAkselerasi, r.lvMesin)
                    * t.pengaliDorongan[turbo];
                p.BrakeDecel = MRUpgrade.RemStok * MRUpgrade.Pengali(u.rem.pengaliRem, r.lvRem);
                p.GripMul = MRUpgrade.Pengali(u.ban.pengaliGrip, r.lvBan);
            }
            return new MRProfilBalap
            {
                puncak = p.MaxSpeed, akselerasi = p.Accel,
                jelajah = MRKelasMobil.TopNyataMs(p.MaxSpeed, p.Accel),
                rem = p.BrakeDecel, grip = p.GripMul,
                tempo = r.tempo > 0.1f ? r.tempo : 1f,
                kejarMaks = r.karetKejar, tungguMaks = r.karetTunggu, gaya = r.gaya ?? "",
            };
        }

        // mobil pemain sekarang, lewat pipeline yang sama dengan di lintasan
        public static CarPhysics Pemain(int car)
        {
            var p = new CarPhysics { MaxSpeed = Bootstrap.CarStats[car, 0], Accel = Bootstrap.CarStats[car, 1] };
            MRUpgradePerforma.Terapkan(p, car);
            return p;
        }

        // lawan balap biasa: sedikit di bawah mobil pemain, rubber band membuatnya tetap dekat
        public static MRProfilBalap Biasa(int carPemain, int urutan)
        {
            var p = Pemain(carPemain);
            float jelajah = MRKelasMobil.TopNyataMs(p.MaxSpeed, p.Accel)
                * (MRPerformaRaja.BiasaDasar + MRPerformaRaja.BiasaLangkah * urutan);
            return new MRProfilBalap
            {
                puncak = p.MaxSpeed, jelajah = jelajah, akselerasi = p.Accel * 0.9f, rem = p.BrakeDecel,
                grip = p.GripMul,
                kejarMaks = MRPerformaRaja.BiasaKejar, tungguMaks = MRPerformaRaja.BiasaTunggu,
            };
        }

        public static string Kesiapan(MRRajaData r, int carRaja)
        {
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, Bootstrap.CarNames.Length - 1);
            var p = Pemain(car);
            float kmh = MRKelasMobil.TopNyataMs(p.MaxSpeed, p.Accel) * 3.6f;
            var raja = Raja(r, carRaja);
            string teks = $"Rasio menang pemain {r.rasioMenang}% • Mobil Raja {raja.jelajah * raja.tempo * 3.6f:0} km/j • mobilmu {kmh:0} km/j • saran {r.kmhSaran}+\n";
            if (r.rank == RankTerakhir)
                return teks + "<color=#FF7A6B>RAJA #1 TERKUAT LEVEL DEWA — lawan terakhir, kalahkan dia DRAGON MARCH jadi milikmu.</color>";
            if (kmh >= r.kmhSaran - 3) return teks + "<color=#7CFF9A>SIAP DUEL — tinggal skill.</color>";
            if (kmh >= r.kmhSaran * 0.93f) return teks + "<color=#FFD54F>PAS-PASAN — upgrade mesin/turbo biar aman.</color>";
            return teks + "<color=#FF7A6B>BELUM SANGGUP — upgrade mobilmu dulu!</color>";
        }
    }
}
