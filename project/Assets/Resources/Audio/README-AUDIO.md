# Midnight Rush — Sound Pack v1 (SFX)

Format: **WAV PCM 16-bit, 44.1 kHz, Mono** — langsung siap diimpor ke **Unity 6** (ringan di RAM Android).
Cara pasang: salin folder `UI/`, `Race/`, `Vehicle/`, dan `Police/` ke `Assets/Resources/Audio/` (atau `Assets/Audio/`).

## Daftar Lengkap File Audio

| File | Durasi | Loop | Kegunaan di Game |
|------|-------:|:----:|------------------|
| `UI/ui_click.wav` | 0.09 dtk | Tidak | Klik tombol menu / HUD utama |
| `UI/ui_back.wav` | 0.11 dtk | Tidak | Tombol kembali / batal |
| `UI/ui_select_car.wav` | 0.32 dtk | Tidak | Pilih mobil / pilih arena |
| `UI/ui_locked.wav` | 0.24 dtk | Tidak | Mobil/event terkunci atau koin kurang |
| `UI/ui_purchase_unlock.wav` | 0.55 dtk | Tidak | Beli mobil / buka Raja baru |
| `Race/race_countdown_beep.wav` | 0.28 dtk | Tidak | Hitungan mundur 3, 2, 1 |
| `Race/race_countdown_go.wav` | 0.75 dtk | Tidak | Tanda start GO! |
| `Race/race_finish_win.wav` | 1.60 dtk | Tidak | Menang balap / kalahkan Raja |
| `Race/race_finish_lose.wav` | 1.25 dtk | Tidak | Kalah balap / gagal misi |
| `Race/cutscene_rival_sting.wav` | 2.40 dtk | Tidak | Intro cutscene Raja / misi tegang |
| `Race/bounty_gain.wav` | 0.26 dtk | Tidak | Bonus koin / poin bounty bertambah |
| `Vehicle/engine_idle_loop.wav` | 2.15 dtk | Ya | Mesin idle (Loop = true, pitch 0.9–1.2) |
| `Vehicle/engine_mid_loop.wav` | 1.95 dtk | Ya | Mesin RPM menengah (crossfade dengan idle/high) |
| `Vehicle/engine_high_loop.wav` | 1.75 dtk | Ya | Mesin RPM tinggi / redline (pitch 0.85–1.35) |
| `Vehicle/gear_shift_upshift.wav` | 0.28 dtk | Tidak | Suara pindah gigi / exhaust pop |
| `Vehicle/nitro_ignite.wav` | 0.95 dtk | Tidak | Awal menyalakan Nitro |
| `Vehicle/nitro_loop.wav` | 1.70 dtk | Ya | Suara Nitro menyala terus (Loop = true) |
| `Vehicle/tire_screech_loop.wav` | 1.75 dtk | Ya | Ban decit saat drift / rem tajam |
| `Vehicle/collision_light.wav` | 0.32 dtk | Tidak | Benturan ringan antar mobil / trotoar |
| `Vehicle/collision_heavy.wav` | 0.75 dtk | Tidak | Tabrakan keras / roadblock |
| `Vehicle/wall_scrape_loop.wav` | 1.60 dtk | Ya | Gesekan guardrail / dinding (Loop = true) |
| `Police/police_siren_loop.wav` | 2.22 dtk | Ya | Sirine polisi kejar-kejaran (Loop = true) |
| `Police/heat_up_alert.wav` | 0.65 dtk | Tidak | Level Heat polisi naik |
| `Police/busted_sting.wav` | 1.40 dtk | Tidak | Tertangkap polisi (BUSTED) |
| `Police/evaded_chime.wav` | 0.85 dtk | Tidak | Berhasil kabur dari polisi (EVADED) |
| `Police/garage_door_open.wav` | 1.60 dtk | Tidak | Pintu rolling door garasi bengkel terbuka |

## Tips Integrasi Cepat di Unity
- **Mesin (3 layer):** Putar `engine_idle_loop`, `engine_mid_loop`, dan `engine_high_loop` secara bersamaan (`Loop = true`), lalu *crossfade* volume & geser `pitch` berdasarkan kecepatan/RPM (`0.85` – `1.35`).
- **Nitro:** Panggil `nitro_ignite` sekali saat tombol ditekan (`PlayOneShot`), lalu nyalakan `nitro_loop` selama tombol ditahan.
- **Drift & Dinding:** Gunakan `tire_screech_loop` saat slip lateral tinggi dan `wall_scrape_loop` saat `touchingWall` aktif.
- **Import Android:** Untuk file pendek (`< 1 dtk`), pakai *Load Type: Decompress On Load* agar nol *latency*. Untuk file `_loop` yang lebih panjang, pakai *Compressed In Memory* dengan format **Vorbis** (Quality ~70%).
- **Backsound / BGM:** Dibuat terpisah lewat track musik instrumental agar bisa di-*mute* independen dari slider SFX.
