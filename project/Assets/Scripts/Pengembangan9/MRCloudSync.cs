// =============================================================================
//  Pengembangan 9 (F11): cloud sync — RANCANGAN + antarmuka, bukan layanan.
//  Tidak ada vendor, jaringan, atau akun. Rancangan: docs/RANCANGAN-CLOUD-
//  MULTIPLAYER.md. Konflik dua perangkat = pemain memilih, tidak ditimpa diam-diam.
// =============================================================================
using System;

namespace MidnightRush
{
    public enum MRKeputusanKonflik { PakaiLokal, PakaiCloud, TanyaPemain }

    [Serializable]
    public class MRRingkasanSave
    {
        public int versi; public int koin; public int bounty;
        public int rajaTerkalahkan; public string diubahPada; public string checksum;
    }

    public interface IMRCloudSync
    {
        // Implementasi layanan dipilih Idin; tidak ada implementasi di patch ini.
        void Unggah(string eksporJson, Action<bool, string> selesai);
        void Unduh(Action<bool, string, string> selesai);
    }

    public static class MRCloudSync
    {
        public static MRRingkasanSave Ringkasan(SaveData d, string waktu)
        {
            int raja = 0;
            if (d.rajaTerkalahkan != null) foreach (var k in d.rajaTerkalahkan) if (k) raja++;
            return new MRRingkasanSave { versi = d.version, koin = d.coins, bounty = 0, rajaTerkalahkan = raja,   // bounty dibuang
                diubahPada = waktu, checksum = MRSaveV4.Checksum(GameSave.KeJson(d)) };
        }

        public static MRKeputusanKonflik Putuskan(MRRingkasanSave lokal, MRRingkasanSave cloud)
        {
            if (cloud == null) return MRKeputusanKonflik.PakaiLokal;
            if (lokal == null) return MRKeputusanKonflik.PakaiCloud;
            if (!string.IsNullOrEmpty(lokal.checksum) && lokal.checksum == cloud.checksum)
                return MRKeputusanKonflik.PakaiLokal;       // isi sama persis
            return MRKeputusanKonflik.TanyaPemain;          // progres beda arah tidak ditebak
        }
    }
}
