// =============================================================================
//  Gerbang E (E10): sambungan kerusakan bodi (prototype, mode visual saja).
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        public const bool KerusakanAktif = false;   // keputusan Idin: kerusakan mobil mati
        MRDamageData damageData = new MRDamageData();
        readonly MRDamageBodi damage = new MRDamageBodi();
        MRPecahan pecahan;
        bool damageKotor;
        bool mobilKotor;    // part berubah: bangun ulang rig pemain

        // dipanggil setelah mobil pemain disiapkan
        void SiapkanTampilanMobil()
        {
            int car = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            // modif body/stiker/underglow dihapus: tidak ada visual part dipasang
            damage.Muat(car);   // nolkan kerusakan lama; visual rusak tidak dipasang lagi
        }

        // kontak = arah dunia dari mobil ke titik benturan; rel = kecepatan relatif m/s
        // Fitur kerusakan mati (perintah Idin): tabrakan hanya getar + bunyi bentur
        // dari pemanggil, mobil tidak rusak, tidak ada pecahan/penyok/asap.
        void Benturan(Vector3 kontak, float rel)
        {
            if (rel > 3f) { adaBentur = true; MRGetar.Getar(45); }
        }

        void SimpanDamage()
        {
            if (damageKotor && GameSave.Store()) damageKotor = false;
        }
    }
}
