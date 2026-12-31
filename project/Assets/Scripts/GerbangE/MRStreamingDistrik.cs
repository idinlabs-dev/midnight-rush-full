// =============================================================================
//  Gerbang E (E2): transisi distrik lewat terowongan/jembatan.
//  Diam -> Menutup (layar gelap) -> Memuat (tujuan dibangun, lama masih ada)
//       -> tukar + unload lama -> Membuka -> Diam.
//  Gagal memuat = tetap di distrik lama; save/heat/bounty tidak disentuh.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public enum MRTahapStreaming { Diam, Menutup, Memuat, Membuka }

    public class MRStreamingDistrik
    {
        public const float DetikTutup = 0.45f, DetikBuka = 0.55f, JedaSetelahTiba = 4f;

        public MRTahapStreaming Tahap { get; private set; } = MRTahapStreaming.Diam;
        public MRDistrikId Tujuan { get; private set; }
        public bool Gagal { get; private set; }
        public float Gelap { get; private set; }   // 0..1 untuk overlay
        float t, jeda;
        int frameMemuat;

        public bool Sibuk => Tahap != MRTahapStreaming.Diam;

        public bool Minta(MRDistrikId asal, MRDistrikId tujuan)
        {
            if (Sibuk || jeda > 0f || asal == tujuan) return false;
            Tujuan = tujuan; Gagal = false; t = 0f; frameMemuat = 0;
            Tahap = MRTahapStreaming.Menutup;
            return true;
        }

        public void Batalkan() { Tahap = MRTahapStreaming.Diam; Gelap = 0f; jeda = 0f; }

        // muat: bangun dunia tujuan TANPA merusak yang lama; true bila berhasil.
        // tukar: pakai dunia baru lalu unload yang lama.
        public void Tick(float dt, Func<MRDistrikId, bool> muat, Action<MRDistrikId> tukar)
        {
            if (jeda > 0f && !Sibuk) jeda -= dt;
            switch (Tahap)
            {
                case MRTahapStreaming.Menutup:
                    t += dt;
                    Gelap = Mathf.Clamp01(t / DetikTutup);
                    if (t >= DetikTutup) Tahap = MRTahapStreaming.Memuat;
                    break;
                case MRTahapStreaming.Memuat:
                    // beri satu frame supaya layar gelap + teks sempat digambar
                    if (frameMemuat++ == 0) break;
                    bool ok = false;
                    try { ok = muat(Tujuan); if (ok) tukar(Tujuan); }
                    catch (Exception e) { ok = false; Debug.LogWarning("[MR_STREAM] " + e.Message); }
                    Gagal = !ok;
                    t = 0f;
                    Tahap = MRTahapStreaming.Membuka;
                    break;
                case MRTahapStreaming.Membuka:
                    t += Mathf.Min(dt, 0.05f);
                    Gelap = 1f - Mathf.Clamp01(t / DetikBuka);
                    if (t >= DetikBuka) { Tahap = MRTahapStreaming.Diam; Gelap = 0f; jeda = JedaSetelahTiba; }
                    break;
            }
        }
    }
}
