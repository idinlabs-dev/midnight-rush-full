// =============================================================================
//  Pengembangan 11 (H9): stiker per panel + lapisan + preset livery pemain,
//  di atas editor P10 (MREditorStiker). Field panel/lapisan ada di
//  MRStikerMobil supaya tidak ada penyimpanan kedua. Logika murni.
// =============================================================================
using System;

namespace MidnightRush
{
    // 0 = kedua pintu (perilaku stiker P10 lama)
    public enum MRPanelStiker { DuaPintu, Kap, PintuKiri, PintuKanan, Atap, BumperDepan, BumperBelakang }

    public static class MREditorStikerBebas
    {
        public const int MaksLapisan = 8;
        public static readonly string[] NamaPanel =
            { "Dua Pintu", "Kap", "Pintu Kiri", "Pintu Kanan", "Atap", "Bumper Depan", "Bumper Belakang" };

        static int Car(int car) => Math.Max(0, Math.Min(car, MRSaveStore.JumlahMobil - 1));

        public static bool Tambah(int car, MRPanelStiker panel, string idBentuk, out string pesan)
        {
            car = Car(car);
            var set = MREditorStiker.Set(car);
            if (set.isi.Length >= MaksLapisan) { pesan = $"Maksimal {MaksLapisan} lapisan."; return false; }
            int atas = 0;
            foreach (var s in set.isi) atas = Math.Max(atas, s.lapisan + 1);
            if (!MREditorStiker.Tambah(car, idBentuk, out pesan)) return false;
            var isi = MREditorStiker.Set(car).isi;
            MREditorStiker.Ubah(car, isi.Length - 1, s => { s.panel = (int)panel; s.lapisan = Math.Min(MaksLapisan - 1, atas); });
            return true;
        }

        // naik/turun satu tingkat: bertukar tempat dengan tetangganya
        public static bool GeserLapisan(int car, int index, int arah)
        {
            var isi = MREditorStiker.Set(Car(car)).isi;
            if (!MREditorStiker.Terbuka || index < 0 || index >= isi.Length) return false;
            var urut = new int[isi.Length];
            for (int i = 0; i < urut.Length; i++) urut[i] = i;
            Array.Sort(urut, (a, b) => isi[a].lapisan != isi[b].lapisan ? isi[a].lapisan.CompareTo(isi[b].lapisan) : a.CompareTo(b));
            int pos = Array.IndexOf(urut, index), tujuan = pos + Math.Sign(arah);
            if (tujuan < 0 || tujuan >= urut.Length || tujuan == pos) return false;
            urut[pos] = urut[tujuan]; urut[tujuan] = index;
            var lama = new int[isi.Length];
            for (int i = 0; i < isi.Length; i++) lama[i] = isi[i].lapisan;
            for (int i = 0; i < urut.Length; i++) isi[urut[i]].lapisan = i;
            if (GameSave.Store()) return true;
            var kembali = MREditorStiker.Set(Car(car)).isi;
            for (int i = 0; i < kembali.Length; i++) kembali[i].lapisan = lama[i];
            return false;
        }

        static MRStikerSet Salin(MRStikerSet s)
        {
            var isi = new MRStikerMobil[s.isi.Length];
            for (int i = 0; i < isi.Length; i++) isi[i] = s.isi[i].Salin();
            return new MRStikerSet { isi = isi };
        }

        // nama sama = timpa preset pemain itu; preset bawaan game tidak disentuh
        public static bool SimpanPresetLivery(int car, string nama, out string pesan)
        {
            var d = GameSave.Data; car = Car(car);
            nama = (nama ?? "").Trim();
            if (nama.Length == 0) { pesan = "Nama preset kosong."; return false; }
            var lama = d.presetLiveryPemain;
            int i = Array.FindIndex(lama, p => p.nama == nama);
            if (i < 0 && lama.Length >= MRSaveV7.MaksPresetLivery) { pesan = $"Maksimal {MRSaveV7.MaksPresetLivery} preset. Hapus dulu."; return false; }
            var baru = new MRPresetLivery[i < 0 ? lama.Length + 1 : lama.Length];
            Array.Copy(lama, baru, lama.Length);
            baru[i < 0 ? lama.Length : i] = new MRPresetLivery
            {
                nama = nama, paintIndex = d.paintPerCar[car], liveryIndex = d.liveryPerCar[car],
                stiker = Salin(d.stikerPerCar[car]),
            };
            d.presetLiveryPemain = baru;
            if (!GameSave.Store()) { d.presetLiveryPemain = lama; pesan = "Gagal menyimpan preset."; return false; }
            pesan = "Preset livery \"" + nama + "\" disimpan.";
            return true;
        }

        // Stiker tambahan dibanding yang sudah ada di mobil tujuan tetap dibayar,
        // supaya preset tidak jadi jalan stiker gratis.
        public static int BiayaMuat(int car, int index)
        {
            var d = GameSave.Data;
            if (index < 0 || index >= d.presetLiveryPemain.Length) return 0;
            int lebih = d.presetLiveryPemain[index].stiker.isi.Length - d.stikerPerCar[Car(car)].isi.Length;
            return Math.Max(0, lebih) * MREditorStiker.Katalog.hargaKoinPerStiker;
        }

        public static bool MuatPresetLivery(int car, int index, out string pesan)
        {
            var d = GameSave.Data; car = Car(car);
            if (index < 0 || index >= d.presetLiveryPemain.Length) { pesan = "Preset tidak ada."; return false; }
            if (!MREkonomi.SudahTerbuka(car)) { pesan = "Beli mobilnya dulu."; return false; }
            var p = d.presetLiveryPemain[index];
            int biaya = BiayaMuat(car, index);
            if (d.coins < biaya) { pesan = $"Koin kurang {biaya - d.coins:N0}."; return false; }
            int cat = d.paintPerCar[car], liv = d.liveryPerCar[car], koin = d.coins;
            int catAktif = d.paintIndex, livAktif = d.liveryIndex;
            var stiker = d.stikerPerCar[car];
            d.coins -= biaya;
            d.paintPerCar[car] = p.paintIndex; d.liveryPerCar[car] = p.liveryIndex;
            if (d.carIndex == car) { d.paintIndex = p.paintIndex; d.liveryIndex = p.liveryIndex; }
            d.stikerPerCar[car] = Salin(p.stiker);
            if (!GameSave.Store())
            {
                d.coins = koin; d.paintPerCar[car] = cat; d.liveryPerCar[car] = liv;
                d.paintIndex = catAktif; d.liveryIndex = livAktif; d.stikerPerCar[car] = stiker;
                pesan = "Gagal menyimpan."; return false;
            }
            pesan = "Preset \"" + p.nama + "\" dipakai" + (biaya > 0 ? $" (-{biaya:N0} koin)." : ".");
            return true;
        }

        public static bool HapusPresetLivery(int index)
        {
            var d = GameSave.Data;
            var lama = d.presetLiveryPemain;
            if (index < 0 || index >= lama.Length) return false;
            var baru = new MRPresetLivery[lama.Length - 1];
            Array.Copy(lama, 0, baru, 0, index);
            Array.Copy(lama, index + 1, baru, index, lama.Length - index - 1);
            d.presetLiveryPemain = baru;
            if (GameSave.Store()) return true;
            d.presetLiveryPemain = lama;
            return false;
        }
    }
}
