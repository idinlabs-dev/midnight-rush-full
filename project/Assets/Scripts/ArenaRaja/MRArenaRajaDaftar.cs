// =============================================================================
//  Midnight Rush - Daftar arena Raja (satu-satunya sumber: rank -> arena).
//  Sekarang: Raja #15 Raka dan #14 Dimas. Raja 13..1 tinggal ditambah:
//    1) tambah satu entri di Semua (arenaId berikutnya: 8, 9, 10, ...),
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
                setengahLebar = 4.5f, bahu = 1.2f, lajur = 2, aiMaxSpeed = 64f, aiLatAcc = 10f, kilapJalan = 0.34f,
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
