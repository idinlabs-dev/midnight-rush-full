// =============================================================================
//  Gerbang E (E10): sambungan kerusakan bodi (prototype, mode visual saja).
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        MRDamageData damageData = new MRDamageData();
        readonly MRDamageBodi damage = new MRDamageBodi();
        MRPecahan pecahan;
        bool damageKotor;
        bool mobilKotor;    // part berubah: bangun ulang rig pemain

        // dipanggil setelah mobil pemain disiapkan
        void SiapkanTampilanMobil()
        {
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            MRPartRig.Terapkan(playerRig, MRPartVisual.Konfig(car));
            MRStikerRig.Terapkan(playerRig, car);
            damage.Muat(car);
            MRPartRig.Kerusakan(playerRig, damage.Area);
            TerapkanDamageLanjut(playerRig, damage.Area, Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1));
            MRModifRig.Terapkan(playerRig, MRGarasiPribadi.Konfig(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1)));
        }

        // kontak = arah dunia dari mobil ke titik benturan; rel = kecepatan relatif m/s
        void Benturan(Vector3 kontak, float rel)
        {
            if (rel > 3f) { adaBentur = true; MRGetar.Getar(45); }
            if (playerRig == null) return;
            var tingkat = damage.Nilai(damageData, rel);
            if (tingkat == MRTingkatDamage.Utuh) return;
            bool naik = damage.Benturan(damageData, rel, Vector3.Dot(kontak, player.Right), Vector3.Dot(kontak, player.Forward));
            if (pecahan == null) pecahan = new GameObject("MR_Pecahan").AddComponent<MRPecahan>();
            pecahan.Sembur(player.Pos + kontak.normalized * 1.6f + Vector3.up * 0.55f, kontak.normalized,
                2 + (int)tingkat * 2, damageData.maksObjekFisika, tingkat == MRTingkatDamage.Berat);
            if (!naik) return;
            damage.Tulis(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1));
            damageKotor = true;
            MRPartRig.Kerusakan(playerRig, damage.Area);
            TerapkanDamageLanjut(playerRig, damage.Area, Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1));
            MRModifRig.SejajarkanBodi(playerRig, MRGarasiPribadi.Konfig(Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1)));
        }

        void SimpanDamage()
        {
            if (damageKotor && GameSave.Store()) damageKotor = false;
        }
    }
}
