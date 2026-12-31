// =============================================================================
//  Pengembangan 9 (F4): rekor waktu per arena/mode/mobil (+ kondisi cuaca).
//  Disimpan di SaveData.rekorId/rekorNilai yang sudah ada; kunci aktivitas
//  lama (Gerbang E) tidak disentuh. Format rekaman ghost: lihat MRGhost.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public struct MRHasilRekor
    {
        public float lama, baru;
        public bool rekorBaru, tersimpan;
        public float Selisih => lama > 0f ? baru - lama : 0f;
    }

    public static class MRRekorPribadi
    {
        // Cerah = tanpa akhiran, supaya kunci baku tetap "arena{0}:{mode}:mobil{1}"
        public static string Kunci(int arena, string mode, int carIndex, MRKondisiCuaca cuaca = MRKondisiCuaca.Cerah) =>
            "arena" + Mathf.Clamp(arena, 0, Bootstrap.ArenaNames.Length - 1) +
            ":" + (string.IsNullOrEmpty(mode) ? "balap" : mode) +
            ":mobil" + Mathf.Clamp(carIndex, 0, Bootstrap.CarNames.Length - 1) +
            (cuaca == MRKondisiCuaca.Cerah ? "" : ":" + cuaca.ToString().ToLowerInvariant());

        public static float Rekor(string kunci) => MRAktivitasLanjut.Rekor(kunci);
        public static float RekorArena(int arena, string mode, int carIndex) => Rekor(Kunci(arena, mode, carIndex));

        // Nilai <=0 berarti belum ada rekor; lebih kecil = lebih baik (waktu).
        public static bool RekorBaru(float lama, float baru) => baru > 0f && (lama <= 0f || baru < lama);

        public static MRHasilRekor Catat(string kunci, float waktu)
        {
            var h = new MRHasilRekor { lama = Rekor(kunci), baru = waktu, tersimpan = true };
            if (!RekorBaru(h.lama, waktu) || float.IsInfinity(waktu)) return h;
            var d = GameSave.Data;
            var id = d.rekorId; var nilai = d.rekorNilai;
            int i = Array.IndexOf(id, kunci);
            if (i < 0) { d.rekorId = MRSaveV4.Tambah(id, kunci); d.rekorNilai = MRSaveV4.Tambah(nilai, waktu); }
            else { d.rekorNilai = (float[])nilai.Clone(); d.rekorNilai[i] = waktu; }
            if (!GameSave.Store()) { d.rekorId = id; d.rekorNilai = nilai; h.tersimpan = false; return h; }
            h.rekorBaru = true;
            return h;
        }
    }
}
