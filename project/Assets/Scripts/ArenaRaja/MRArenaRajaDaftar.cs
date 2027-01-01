// =============================================================================
//  Midnight Rush - Daftar arena Raja (satu-satunya sumber: rank -> arena).
//  Sekarang: Raja #15..#10 (Raka, Dimas, Sinta, Bimo, Rian, Putri). Raja 9..1 tinggal ditambah:
//    1) tambah satu entri di Semua (arenaId berikutnya: 12, 13, 14, ...),
//    2) tambah entri rank yang sama di tools/buat_arena_raja.py lalu jalankan,
//    3) selesai. Duel, nama arena, dunia, banner, finis otomatis ikut.
//  Raja tanpa entri tetap duel di Cikampek-Purwakarta seperti sebelumnya.
//  File ini sengaja C# murni (tanpa Resources.Load) supaya aman dipakai dari
//  inisialisasi statis mana pun.
// =============================================================================
namespace MidnightRush.Arenas
{
    public sealed class MRArenaRajaInfo
    {
        public int rank;
        public int arenaId;            // disimpan di PlayerPrefs/kunci rekor: JANGAN diubah setelah rilis
        public string key, folder, nama, subjudul, teksFinis, teksRute;
        public float setengahLebar, bahu;
        public int lajur;
        public float aiMaxSpeed, aiLatAcc;
        public float kilapJalan;       // roughness aspal: kecil = basah/mengkilap
        // cahaya (RGB)
        public float[] arahMatahari, matahari, ambLangit, ambTanah, kabut, langitAtas, cakrawala;
        public float kabutRapat;
        // arena malam (#13): bagian atlas dengan uv.y < batasNyala memancar sendiri sekuat kuatNyala
        public bool malam;
        public float batasNyala, kuatNyala;
        public float jarakPandang = 1f;   // pengali radius streaming (kabut tebal = boleh lebih dekat)
    }

    public static class MRArenaRajaDaftar
    {
        public const int IdPertama = 6;        // 0..5 sudah dipakai arena lama
        public const int ArenaBawaan = 4;      // Cikampek-Purwakarta
        public const string Atribusi = "Peta arena Raja © OpenStreetMap contributors (ODbL).";

        public static readonly MRArenaRajaInfo[] Semua =
        {
            new MRArenaRajaInfo
            {
                rank = 15, arenaId = 6, key = "raja15_cipondoh", folder = "ArenaRaja/raja15/",
                nama = "Sawah Cipondoh", subjudul = "Desa Cipondoh, Tirtamulya • aspal basah, banyak tikungan • 5,1 km",
                teksFinis = "FINIS CIPONDOH!", teksRute = "Desa Cipondoh",
                setengahLebar = 4.5f, bahu = 1.2f, lajur = 2, aiMaxSpeed = 64f, aiLatAcc = 10f, kilapJalan = 0.6f,
                arahMatahari = new[] { 0.40f, 0.75f, -0.50f }, matahari = new[] { 1.20f, 1.20f, 1.18f },
                ambLangit = new[] { 0.62f, 0.72f, 0.86f }, ambTanah = new[] { 0.30f, 0.30f, 0.22f },
                kabut = new[] { 0.34f, 0.40f, 0.44f }, kabutRapat = 0.0040f,
                langitAtas = new[] { 0.36f, 0.44f, 0.54f }, cakrawala = new[] { 0.71f, 0.76f, 0.78f },
            },
            new MRArenaRajaInfo
            {
                rank = 14, arenaId = 7, key = "raja14_suryacipta", folder = "ArenaRaja/raja14/",
                nama = "Industri Suryacipta", subjudul = "Kawasan Industri Suryacipta, Karawang • lorong beton agresif • 4,5 km",
                teksFinis = "FINIS SURYACIPTA!", teksRute = "Kawasan Suryacipta",
                setengahLebar = 7.0f, bahu = 1.5f, lajur = 4, aiMaxSpeed = 64f, aiLatAcc = 10f, kilapJalan = 0.80f,
                arahMatahari = new[] { -0.55f, 0.42f, -0.72f }, matahari = new[] { 2.30f, 1.25f, 0.65f },
                ambLangit = new[] { 0.62f, 0.44f, 0.50f }, ambTanah = new[] { 0.34f, 0.22f, 0.16f },
                kabut = new[] { 0.52f, 0.18f, 0.08f }, kabutRapat = 0.0036f,
                langitAtas = new[] { 0.23f, 0.16f, 0.31f }, cakrawala = new[] { 0.96f, 0.42f, 0.20f },
            },
            new MRArenaRajaInfo
            {
                rank = 13, arenaId = 8, key = "raja13_malioboro", folder = "ArenaRaja/raja13/",
                nama = "Malam Malioboro", subjudul = "Jalan Malioboro, Yogyakarta • tikungan patah di antara ruko • 4,5 km",
                teksFinis = "FINIS MALIOBORO!", teksRute = "Jalan Malioboro",
                setengahLebar = 5.0f, bahu = 1.2f, lajur = 2, aiMaxSpeed = 64f, aiLatAcc = 10f, kilapJalan = 0.62f,
                arahMatahari = new[] { -0.30f, 0.80f, 0.52f }, matahari = new[] { 0.42f, 0.42f, 0.62f },
                ambLangit = new[] { 0.44f, 0.36f, 0.54f }, ambTanah = new[] { 0.46f, 0.30f, 0.18f },
                kabut = new[] { 0.085f, 0.050f, 0.125f }, kabutRapat = 0.0050f,
                langitAtas = new[] { 0.04f, 0.055f, 0.17f }, cakrawala = new[] { 0.28f, 0.19f, 0.36f },
                malam = true, batasNyala = 0.4375f, kuatNyala = 0.8f, jarakPandang = 0.82f,
            },
            new MRArenaRajaInfo
            {
                rank = 12, arenaId = 9, key = "raja12_ikn", folder = "ArenaRaja/raja12/",
                nama = "Sumbu Nusantara", subjudul = "IKN Nusantara, Kalimantan Timur • poros lebar, lurus panjang • 7,3 km",
                teksFinis = "FINIS NUSANTARA!", teksRute = "IKN Nusantara",
                setengahLebar = 8.0f, bahu = 2.0f, lajur = 4, aiMaxSpeed = 78f, aiLatAcc = 10f, kilapJalan = 0.72f,
                arahMatahari = new[] { 0.35f, 0.86f, 0.36f }, matahari = new[] { 1.75f, 1.62f, 1.42f },
                ambLangit = new[] { 0.60f, 0.74f, 0.96f }, ambTanah = new[] { 0.28f, 0.34f, 0.22f },
                kabut = new[] { 0.36f, 0.53f, 0.74f }, kabutRapat = 0.0022f,
                langitAtas = new[] { 0.17f, 0.44f, 0.84f }, cakrawala = new[] { 0.74f, 0.87f, 0.96f },
            },
            new MRArenaRajaInfo
            {
                rank = 11, arenaId = 10, key = "raja11_braga", folder = "ArenaRaja/raja11/",
                nama = "Senja Braga", subjudul = "Jalan Braga – Alun-alun Bandung • tikungan drift • 3,3 km",
                teksFinis = "FINIS ALUN-ALUN!", teksRute = "Braga - Alun-alun",
                setengahLebar = 6.0f, bahu = 1.5f, lajur = 2, aiMaxSpeed = 64f, aiLatAcc = 10f, kilapJalan = 0.58f,
                arahMatahari = new[] { -0.74f, 0.34f, -0.58f }, matahari = new[] { 1.65f, 1.05f, 0.62f },
                ambLangit = new[] { 0.62f, 0.50f, 0.64f }, ambTanah = new[] { 0.44f, 0.30f, 0.22f },
                kabut = new[] { 0.46f, 0.24f, 0.17f }, kabutRapat = 0.0040f,
                langitAtas = new[] { 0.22f, 0.17f, 0.39f }, cakrawala = new[] { 1.00f, 0.59f, 0.27f },
                batasNyala = 0.4375f, kuatNyala = 0.95f, jarakPandang = 0.85f,
            },
            new MRArenaRajaInfo
            {
                rank = 10, arenaId = 11, key = "raja10_losari", folder = "ArenaRaja/raja10/",
                nama = "Neon Losari", subjudul = "Pantai Losari, Makassar • tepi laut, senja neon, adu mepet • 4,0 km",
                teksFinis = "FINIS LOSARI!", teksRute = "Pantai Losari",
                setengahLebar = 5.5f, bahu = 1.2f, lajur = 2, aiMaxSpeed = 70f, aiLatAcc = 10f, kilapJalan = 0.48f,
                arahMatahari = new[] { -0.92f, 0.30f, 0.12f }, matahari = new[] { 1.30f, 0.72f, 0.70f },
                ambLangit = new[] { 0.52f, 0.46f, 0.76f }, ambTanah = new[] { 0.34f, 0.22f, 0.34f },
                kabut = new[] { 0.34f, 0.17f, 0.34f }, kabutRapat = 0.0036f,
                langitAtas = new[] { 0.10f, 0.12f, 0.36f }, cakrawala = new[] { 1.00f, 0.43f, 0.55f },
                malam = true, batasNyala = 0.4375f, kuatNyala = 1.20f, jarakPandang = 0.85f,
            },
        };

        public static MRArenaRajaInfo CariArena(int arenaId)
        {
            foreach (var a in Semua) if (a.arenaId == arenaId) return a;
            return null;
        }

        public static MRArenaRajaInfo CariRank(int rank)
        {
            foreach (var a in Semua) if (a.rank == rank) return a;
            return null;
        }

        public static bool Ada(int arenaId) => CariArena(arenaId) != null;

        public static int ArenaUntukRank(int rank) { var a = CariRank(rank); return a != null ? a.arenaId : ArenaBawaan; }

        // Nama arena berindeks id: 0..5 dari game, 6 dst dari daftar ini.
        public static string[] NamaArena(params string[] dasar)
        {
            int maks = dasar.Length - 1;
            foreach (var a in Semua) if (a.arenaId > maks) maks = a.arenaId;
            var hasil = new string[maks + 1];
            for (int i = 0; i < hasil.Length; i++) hasil[i] = i < dasar.Length ? dasar[i] : dasar[ArenaBawaan];
            foreach (var a in Semua) hasil[a.arenaId] = a.nama;
            return hasil;
        }
    }
}
