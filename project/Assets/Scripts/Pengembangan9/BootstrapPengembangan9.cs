// =============================================================================
//  Pengembangan 9: sambungan ke Bootstrap (partial, pola Gerbang B-E).
//  Tetap satu jalur StartRace()/StartJelajah(). Di sini: sesi (rematch, kelas,
//  rekor, impound) dan hasil. Menu: ...Menu.cs, polisi: ...Polisi.cs,
//  ghost/cuaca/damage: ...Efek.cs.
// =============================================================================
using UnityEngine;

namespace MidnightRush
{
    public partial class Bootstrap
    {
        bool rematchAktif;
        MRTantanganKelasData kelasAktif;
        MRKontrakSulitData sulitAktif;
        int tokenRematch, tokenKelas, tokenSulit;
        float targetKelas;
        bool sesiPakaiBot, sesiP9Balap;
        int mobilSesi, arenaSesi;
        string kunciSesi;

        void SiapkanPengembangan9()
        {
            MREndgame.Muat(); MRTantanganKelas.Muat(); MRHeatPerMobil.Muat(); MRCuacaDinamis.Muat();
            ghostData = MRP9Data.Muat<MRGhostData>("rekor-ghost");
            ghostData.arenaGhost = ghostData.arenaGhost ?? new int[0];
            BangunMenuP9();
            BangunHudP9();
            if (tiraiStreaming != null) tiraiStreaming.transform.SetAsLastSibling();
        }

        void ResetModeP9()
        {
            rematchAktif = false;
            kelasAktif = null;
            sulitAktif = null;
        }

        // ================= Mulai =================
        void MulaiRematch(int rank)
        {
            if (!MREndgame.RematchTerbuka(rank)) return;
            ResetModeP9();
            BersihkanKejaran();
            AkhiriJelajah();
            autoplay = false;
            tantangan = MRJenisTantangan.Tidak;
            rajaDuel = MRRajaPenuh.Untuk(rank);
            rematchAktif = true;
            duelAktif = true;
            duelMenang = false;
            StartRace();
            if (screen != Screen.Balap) { duelAktif = false; rematchAktif = false; }
        }

        void MulaiKelas(MRTantanganKelasData t)
        {
            int car = MRTantanganKelas.MobilSiap(t);
            if (car < 0 || !MRTantanganKelas.BolehStart(t, car, out _))
            {
                MRTantanganKelas.BolehStart(t, car < 0 ? GameSave.Data.carIndex : car, out var alasan);
                PesanEndgame(alasan);
                return;
            }
            PilihMobilDiam(car);
            ResetModeP9();
            BersihkanKejaran();
            AkhiriJelajah();
            autoplay = false;
            duelAktif = false;
            tantangan = MRJenisTantangan.Tidak;
            kelasAktif = t;
            StartRace();
            if (screen != Screen.Balap) kelasAktif = null;
        }

        void MulaiSulit(MRKontrakSulitData k)
        {
            if (!MREndgame.EndgameTerbuka()) return;
            StartJelajah();
            if (screen != Screen.Balap) return;
            sulitAktif = k;
            MulaiKontrak();
            if (!kontrak.Aktif) sulitAktif = null;
        }

        void PilihMobilDiam(int car)
        {
            var d = GameSave.Data;
            car = MRMuseumMobil.MigrasiIndeks(car);   // arsip museum tidak bisa dipakai
            d.carIndex = car;
            d.paintIndex = d.paintPerCar[car];
            d.liveryIndex = d.liveryPerCar[car];
            GameSave.Store();
        }

        // ================= Sesi (dipanggil di akhir StartRace) =================
        void SiapkanSesiP9(int arenaIdx)
        {
            mobilSesi = Mathf.Clamp(GameSave.Data.carIndex, 0, CarNames.Length - 1);
            arenaSesi = arenaIdx;
            sesiPakaiBot = autoplay;
            sesiP9Balap = !MRGerbangB.SedangJelajah;
            SiapkanCuacaP9();
            BersihkanGhost();
            tokenRematch = tokenKelas = 0;
            if (!sesiP9Balap) return;

            if (rematchAktif) tokenRematch = MREndgame.MulaiRematch(rajaDuel.rank);
            if (kelasAktif != null)
            {
                tokenKelas = MRTantanganKelas.MulaiSesi();
                float jarak = pointToPoint ? finishS - startOffset : spline.Length * 2f;
                targetKelas = MRTantanganKelas.TargetDetik(kelasAktif, jarak);
                hudTantangan.color = Palette.Gold;
                hudTantangan.text = $"{kelasAktif.nama}  •  target {FormatTime(targetKelas)}";
            }
            string mode = rematchAktif ? "rematch" : kelasAktif != null ? "kelas" : duelAktif ? "duel"
                : tantangan == MRJenisTantangan.Sprint ? "sprint" : tantangan == MRJenisTantangan.TimeTrial ? "timetrial" : "balap";
            kunciSesi = MRRekorPribadi.Kunci(arenaIdx, mode, mobilSesi, cuacaSesi);
            SiapkanGhost(arenaIdx);
        }

        // dipanggil tiap frame balapan berjalan
        void UpdateSesiP9()
        {
            if (!sesiP9Balap) return;
            sesiPakaiBot |= autoplay;
            UpdateGhost();
            if (kelasAktif != null && phase == RacePhase.Racing)
            {
                float sisa = targetKelas - raceTime;
                hudTantangan.text = $"{kelasAktif.nama}  •  sisa {Mathf.Max(0f, sisa):0.0} dtk";
                hudTantangan.color = sisa < 10f ? new Color(1f, 0.4f, 0.4f) : Palette.Gold;
            }
        }

        // ================= Hasil =================
        // dipanggil setelah layar hasil tampil, sekali per sesi balap
        void SelesaikanSesiP9()
        {
            if (!sesiP9Balap) return;
            sesiP9Balap = false;
            MRHeatPerMobil.SesiSelesai(mobilSesi);
            bool gagalTrial = tantangan == MRJenisTantangan.TimeTrial && (timeTrial == null || !timeTrial.Berhasil);
            if (sesiPakaiBot) { hasilBody.text += "\nAutoplay dipakai: rekor & ghost tidak dicatat."; perekam.Batal(); }
            else if (!gagalTrial && waktuFinisPemain > 0f)
            {
                var h = MRRekorPribadi.Catat(kunciSesi, waktuFinisPemain);
                if (h.rekorBaru)
                {
                    bool ghost = SimpanGhost(waktuFinisPemain);
                    hasilBody.text += "\nREKOR BARU " + FormatTime(h.baru) +
                        (h.lama > 0f ? $"  ({h.Selisih:0.0} dtk)" : "") + (ghost ? "  • ghost tersimpan" : "");
                }
                else if (h.tersimpan) hasilBody.text += $"\nRekor: {FormatTime(h.lama)}  (+{h.Selisih:0.0} dtk)";
                else hasilBody.text += "\nRekor gagal disimpan.";
            }
            perekam.Batal();
            hasilBody.fontSize = Mathf.Min(hasilBody.fontSize, 34);
            RefreshCoins();
        }

        void HasilRematch()
        {
            var r = rajaDuel;
            var lawan = aiCars.Count > 0 ? aiCars[0] : null;
            duelMenang = lawan == null || !lawan.Finished || lawan.FinishTime > waktuFinisPemain;
            bool menang = duelMenang && !sesiPakaiBot;
            bool sah = MREndgame.SelesaikanRematch(tokenRematch, menang, out int koin);
            jenisHasil = JenisHasil.Duel;
            hasilTitle.text = duelMenang ? $"REMATCH #{r.rank} DIMENANGKAN" : "REMATCH KALAH";
            hasilTitle.color = duelMenang ? Palette.Gold : Color.white;
            hasilBody.fontSize = 34;
            hasilBody.text = $"{r.name} \"{r.alias}\"\nWaktumu: {FormatTime(waktuFinisPemain)}\n" +
                (!duelMenang ? "Progres dan koinmu utuh."
                : sesiPakaiBot ? "Tanpa hadiah karena autoplay dipakai."
                : sah ? $"Hadiah rematch: +{Koin(koin)} koin • menang ke-{MREndgame.Menang(r.rank)}\nBerikutnya: {Koin(MREndgame.HadiahRematch(MREndgame.Data, r.rank, MREndgame.Menang(r.rank)))} koin"
                : "Gagal menyimpan hadiah. Belum ada yang berubah.");
            AturTombolHasil("REMATCH LAGI", "KEMBALI KE MENU");
            AkhiriLayarBalap();
        }

        void HasilKelas()
        {
            var t = kelasAktif;
            float waktu = sesiPakaiBot ? 0f : waktuFinisPemain;
            bool sah = MRTantanganKelas.Selesaikan(tokenKelas, t, waktu, targetKelas, out bool berhasil, out int koin);
            jenisHasil = JenisHasil.Tantangan;
            hasilTitle.text = berhasil ? "TANTANGAN KELAS LOLOS!" : "TANTANGAN GAGAL";
            hasilTitle.color = berhasil ? Palette.Gold : Color.white;
            hasilBody.fontSize = 34;
            hasilBody.text = $"{t.nama} ({t.kelas})\nWaktu: {FormatTime(waktuFinisPemain)}  •  target {FormatTime(targetKelas)}\n" +
                (berhasil ? $"Hadiah: +{Koin(koin)} koin\nSaldo: {Koin(GameSave.Data.coins)} koin"
                : sesiPakaiBot ? "Tidak sah karena autoplay dipakai."
                : sah ? $"Terlambat {waktuFinisPemain - targetKelas:0.0} dtk. Upgrade atau ulangi."
                : "Gagal menyimpan hadiah. Belum ada yang berubah.");
            hudTantangan.text = "";
            AturTombolHasil("ULANGI", "KEMBALI KE MENU");
            AkhiriLayarBalap();
        }

        void AkhiriLayarBalap()
        {
            engineSrc.Stop(); driftSrc.Stop();
            if (camRig != null) { camRig.Dispose(); camRig = null; }
            Show(Screen.Hasil);
        }
    }
}
