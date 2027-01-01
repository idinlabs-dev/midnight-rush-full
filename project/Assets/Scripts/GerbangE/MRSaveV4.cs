// =============================================================================
//  Gerbang E (E9): save v4 — helper + export/import tervalidasi.
//  Field v4 ada di SaveData, migrasi v3->v4 di MRSaveStore (cadangan .v3.bak).
//  Checksum hanya mendeteksi berkas rusak/terpotong, bukan anti-cheat.
// =============================================================================
using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MidnightRush
{
    [Serializable]
    public class MRSaveEkspor { public string format; public int versi; public string checksum; public string data; }

    public static class MRSaveV4
    {
        public const int VersiBaru = 4;
        public const string Format = "midnight-rush-save";
        public const string NamaBerkas = "midnight-rush-export.json";

        public static bool PerluMigrasi(int versiSave) => versiSave < VersiBaru;

        public static T[] Tambah<T>(T[] a, T x)
        {
            var b = new T[(a?.Length ?? 0) + 1];
            if (a != null) Array.Copy(a, b, a.Length);
            b[b.Length - 1] = x;
            return b;
        }

        public static string Checksum(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (var c in Encoding.UTF8.GetBytes(s ?? "")) { h ^= c; h *= 1099511628211UL; }
            return h.ToString("x16");
        }

        public static string Ekspor()
        {
            string data = GameSave.KeJson(GameSave.Data);
            return JsonUtility.ToJson(new MRSaveEkspor { format = Format, versi = GameSave.Data.version, checksum = Checksum(data), data = data });
        }

        // hanya memeriksa; tidak mengubah apa pun
        public static bool Periksa(string teks, out SaveData hasil, out string pesan)
        {
            hasil = null;
            try
            {
                var e = string.IsNullOrEmpty(teks) ? null : JsonUtility.FromJson<MRSaveEkspor>(teks);
                if (e == null || e.format != Format) { pesan = "Bukan berkas save Midnight Rush."; return false; }
                if (e.versi < 1 || e.versi > MRSaveStore.Versi) { pesan = $"Versi save {e.versi} tidak didukung."; return false; }
                if (e.checksum != Checksum(e.data)) { pesan = "Berkas rusak atau sudah diubah."; return false; }
                if (e.data == null || !e.data.Contains("\"coins\"")) { pesan = "Isi save tidak lengkap."; return false; }
                var d = GameSave.DariJson(e.data);
                if (d == null || d.coins < 0) { pesan = "Isi save tidak wajar."; return false; }
                d.bounty = 0;   // bounty dibuang, field lama diabaikan
                hasil = d;
                pesan = $"Save v{e.versi}: {d.coins:N0} koin.";
                return true;
            }
            catch (Exception) { pesan = "Berkas tidak bisa dibaca."; return false; }
        }

        public static string JalurBerkas() => Path.Combine(Application.persistentDataPath, NamaBerkas);
    }
}
