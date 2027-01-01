// Uji logika arena Raja di luar Unity, memanggil KODE GAME yang sudah dikompilasi.
// (Lihat LAPORAN.md. Bukan pengganti tes di Unity/HP.)
using System;
using System.IO;
using MidnightRush;
using MidnightRush.Arenas;
using UnityEngine;

class Uji
{
    static int gagal;
    static void Cek(bool ok, string l) { Console.WriteLine((ok ? "LULUS " : "GAGAL ") + l); if (!ok) gagal++; }

    // balapan AI sendirian (tanpa rubber band) dengan profil yang sama di tiap rute
    static float Balap(Spline sp, float start, float finish, out float sMaks)
    {
        var p = new MRProfilBalap { puncak = 75f, jelajah = 68f, akselerasi = 14f, rem = 30f, grip = 1f, tempo = 0.883f, gaya = "grip" };
        var a = new MRKeadaanAI { S = start, Speed = 0f };
        Func<float, float> k = s => { sp.SampleAt(s, out _, out _, out float c); return c; };
        float t = 0f, dt = 1f / 60f;
        while (a.S < finish && t < 900f) { MRPembalapAI.Langkah(a, p, dt, 0f, k, t, 1f, false); t += dt; }
        sMaks = a.S; return t;
    }

    static int Main(string[] arg)
    {
        string res = arg[0];
        Cek(MRArenaRajaDaftar.ArenaUntukRank(15) == 6 && MRArenaRajaDaftar.ArenaUntukRank(14) == 7, "Raka -> arena 6, Dimas -> arena 7");
        bool lain = true; for (int r = 1; r <= 9; r++) lain &= MRArenaRajaDaftar.ArenaUntukRank(r) == 4;
        Cek(lain, "Raja #1..#9 tetap Cikampek (4)");
        Cek(MRArenaResmi.Petakan(6) == 6 && MRArenaResmi.Petakan(7) == 7, "duel tidak dipetakan balik ke Cikampek");
        bool lama = true; foreach (var x in new[] { -1, 0, 1, 2, 3, 4, 99 }) lama &= MRArenaResmi.Petakan(x) == 4;
        Cek(lama && MRArenaResmi.Petakan(5) == 5, "indeks arena save lama tetap dipetakan seperti dulu");
        Cek(MRArenaResmi.PetakanPilihan(6) == 4 && MRArenaResmi.PetakanPilihan(7) == 4 && MRArenaResmi.PetakanPilihan(5) == 5, "arena Raja tidak bisa jadi pilihan bebas di save");
        Cek(MRArenaResmi.SekaliJalan(6) && MRArenaResmi.SekaliJalan(7), "arena Raja point-to-point");
        Cek(MRArenaRajaDaftar.ArenaUntukRank(13) == 8 && MRArenaRajaDaftar.ArenaUntukRank(12) == 9, "Sinta -> arena 8, Bimo -> arena 9");
        Cek(MRArenaResmi.Petakan(8) == 8 && MRArenaResmi.Petakan(9) == 9, "duel Sinta/Bimo tidak dipetakan balik ke Cikampek");
        Cek(MRArenaResmi.PetakanPilihan(8) == 4 && MRArenaResmi.PetakanPilihan(9) == 4, "arena 8/9 tidak bisa jadi pilihan bebas di save");
        Cek(MRArenaResmi.SekaliJalan(8) && MRArenaResmi.SekaliJalan(9), "arena 8/9 point-to-point");
        var nama = MRArenaRajaDaftar.NamaArena("a", "a", "a", "a", "a", "b");
        Cek(nama.Length == 12 && nama[10] == "Senja Braga" && nama[11] == "Neon Losari" && nama[6] == "Sawah Cipondoh" && nama[7] == "Industri Suryacipta" && nama[8] == "Malam Malioboro" && nama[9] == "Sumbu Nusantara" && nama[5] == "b", "nama arena indeks 0..11");

        Cek(MRArenaRajaDaftar.ArenaUntukRank(11) == 10 && MRArenaRajaDaftar.ArenaUntukRank(10) == 11, "Rian -> arena 10, Putri -> arena 11");
        Cek(MRArenaResmi.Petakan(10) == 10 && MRArenaResmi.Petakan(11) == 11, "duel Rian/Putri tidak dipetakan balik ke Cikampek");
        Cek(MRArenaResmi.PetakanPilihan(10) == 4 && MRArenaResmi.PetakanPilihan(11) == 4, "arena 10/11 tidak bisa jadi pilihan bebas di save");
        Cek(MRArenaResmi.SekaliJalan(10) && MRArenaResmi.SekaliJalan(11), "arena 10/11 point-to-point");
        foreach (var info in MRArenaRajaDaftar.Semua)
        {
            var rute = MRArenaRajaRute.Urai(File.ReadAllText(Path.Combine(res, info.folder, "route.txt")));
            var sp = new Spline(rute.titik, 6, true);
            float start = sp.CumLen[sp.NearestIndex(rute.Titik(rute.startS), 0, sp.Count)];
            float finish = sp.CumLen[sp.NearestIndex(rute.Titik(rute.finishS), 0, sp.Count)];
            float kmax = 0f; foreach (var c in sp.Curvature) kmax = Mathf.Max(kmax, c);
            Cek(start > 40f, $"{info.key}: ada ruang di belakang grid (start {start:0} m)");
            Cek(sp.Length - finish > 170f, $"{info.key}: sisa jalan sesudah finis {sp.Length - finish:0} m (AI berhenti +160 m)");
            Cek(1f / kmax > info.setengahLebar + info.bahu, $"{info.key}: radius tikungan terkecil {1f / kmax:0.0} m > setengah jalan+bahu");
            // dua lapis aspal yang berimpit akan berkedip (z-fighting): tidak boleh ada
            int impit = 0;
            for (float u = 0f; u < sp.Length; u += 4f)
            {
                sp.SampleAt(u, out var pu, out _, out _);
                for (float w = u + 80f; w < sp.Length; w += 4f)
                {
                    sp.SampleAt(w, out var pw, out _, out _);
                    float dx = pu.x - pw.x, dz = pu.z - pw.z, batas = info.setengahLebar + info.bahu;
                    if (dx * dx + dz * dz < batas * batas) { impit++; break; }
                }
            }
            Cek(impit == 0, $"{info.key}: jalan tidak berimpit dengan dirinya sendiri");
            float t = Balap(sp, start, finish, out float s);
            Cek(s >= finish, $"{info.key}: AI selesai {finish - start:0} m dalam {t:0.0} s (rata-rata {(finish - start) / t * 3.6f:0} km/j)");
        }
        var ck = File.ReadAllText(Path.Combine(res, "ArenaCikampek/World/route.txt"));
        var pts = new System.Collections.Generic.List<Vector3>(); float cs = 0, cf = 0;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var l in ck.Split('\n'))
        {
            var f = l.Trim().Split(' ');
            if (f[0] == "R") { cs = float.Parse(f[1], inv); cf = float.Parse(f[2], inv); }
            if (f[0] == "P") pts.Add(new Vector3(float.Parse(f[1], inv), 0, float.Parse(f[2], inv)));
        }
        float tc = Balap(new Spline(pts.ToArray(), 48), cs, cf, out _);
        Console.WriteLine($"INFO  pembanding Cikampek: {cf - cs:0} m dalam {tc:0.0} s (rata-rata {(cf - cs) / tc * 3.6f:0} km/j)");
        Console.WriteLine(gagal == 0 ? "SEMUA LULUS" : gagal + " GAGAL");
        return gagal;
    }
}
