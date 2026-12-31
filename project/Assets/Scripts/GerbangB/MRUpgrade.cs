// =============================================================================
//  Midnight Rush - Gerbang B (B3): upgrade Mesin / Ban / Rem / Nitro per mobil.
//  Tingkat 0 = stok (pengali 1.0, rasa berkendara tidak berubah).
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public enum MRKategoriUpgrade { Mesin, Ban, Rem, Nitro }

    public static class MRUpgrade
    {
        public const int TingkatMaks = MRSaveStore.TingkatMaks;
        public const float RemStok = 30f;
        public static readonly string[] NamaTingkat = { "Stok", "Jalanan", "Pro", "Balap" };

        static int[] Level(MRKategoriUpgrade k)
        {
            var d = GameSave.Data;
            switch (k)
            {
                case MRKategoriUpgrade.Mesin: return d.upgradeMesin;
                case MRKategoriUpgrade.Ban: return d.upgradeBan;
                case MRKategoriUpgrade.Rem: return d.upgradeRem;
                default: return d.upgradeNitro;
            }
        }

        static JalurUpgrade Jalur(MRKategoriUpgrade k)
        {
            var u = MREkonomi.Katalog.upgrade;
            switch (k)
            {
                case MRKategoriUpgrade.Mesin: return u.mesin;
                case MRKategoriUpgrade.Ban: return u.ban;
                case MRKategoriUpgrade.Rem: return u.rem;
                default: return u.nitro;
            }
        }

        public static int Level(int car, MRKategoriUpgrade k)
        {
            var a = Level(k);
            return a == null || car < 0 || car >= a.Length ? 0 : Mathf.Clamp(a[car], 0, TingkatMaks);
        }

        public static int HargaBerikutnya(int car, MRKategoriUpgrade k)
        {
            int l = Level(car, k);
            return l >= TingkatMaks ? -1 : Jalur(k).harga[l + 1];
        }

        public static bool CobaBeli(int car, MRKategoriUpgrade k, out string pesan)
        {
            var d = GameSave.Data;
            if (!MREkonomi.SudahTerbuka(car)) { pesan = "Beli mobilnya dulu."; return false; }
            int harga = HargaBerikutnya(car, k);
            if (harga < 0) { pesan = "Sudah tingkat maksimum."; return false; }
            if (d.coins < harga) { pesan = $"Koin kurang {harga - d.coins:N0}."; return false; }
            var lv = Level(k);
            d.coins -= harga;
            lv[car]++;
            if (!GameSave.Store())
            {
                d.coins += harga;
                lv[car]--;
                pesan = "Gagal menyimpan. Koin tidak dipotong.";
                return false;
            }
            pesan = $"{k} naik ke {NamaTingkat[lv[car]]}!";
            return true;
        }

        public static float Pengali(float[] a, int level) =>
            a == null || a.Length == 0 ? 1f : a[Mathf.Clamp(level, 0, a.Length - 1)];

        // Dipanggil setelah MaxSpeed & Accel diisi angka dasar mobil.
        public static void Terapkan(CarPhysics p, int car)
        {
            var u = MREkonomi.Katalog.upgrade;
            int m = Level(car, MRKategoriUpgrade.Mesin);
            p.MaxSpeed *= Pengali(u.mesin.pengaliTopSpeed, m);
            p.Accel *= Pengali(u.mesin.pengaliAkselerasi, m);
            p.GripMul = Pengali(u.ban.pengaliGrip, Level(car, MRKategoriUpgrade.Ban));
            p.BrakeDecel = RemStok * Pengali(u.rem.pengaliRem, Level(car, MRKategoriUpgrade.Rem));
            p.NitroKapasitas = Pengali(u.nitro.pengaliKapasitas, Level(car, MRKategoriUpgrade.Nitro));
        }

        // Angka pratinjau "sebelum -> sesudah" untuk satu kategori pada tingkat tertentu.
        public static string Pratinjau(float topSpeed, float accel, MRKategoriUpgrade k, int level)
        {
            var u = MREkonomi.Katalog.upgrade;
            switch (k)
            {
                case MRKategoriUpgrade.Mesin:
                    return $"{topSpeed * Pengali(u.mesin.pengaliTopSpeed, level) * 3.6f:0} km/j";
                case MRKategoriUpgrade.Ban:
                    return $"grip {Pengali(u.ban.pengaliGrip, level) * 100f:0}%";
                case MRKategoriUpgrade.Rem:
                    return $"rem {Pengali(u.rem.pengaliRem, level) * 100f:0}%";
                default:
                    return $"tabung {Pengali(u.nitro.pengaliKapasitas, level) * 100f:0}%";
            }
        }
    }
}
