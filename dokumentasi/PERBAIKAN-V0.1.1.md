# Midnight Rush v0.1.1 — Perbaikan Bug Video HP (29 Des 2026)

APK: `build/midnight-rush-v0.1.1.apk` — **51.569.005 byte**, release errors=0,
IL2CPP ARM64, ASTC, `com.idin.midnightrush` versionName 0.1.1 versionCode 2,
screenOrientation=11 (sensorLandscape, portrait mati). Terverifikasi aapt2.

## Sumber tiap file (perintah Idin: ngoding diserahkan ke ChatGPT + Lovable)
- **ChatGPT** (chatgpt.com): `Game.cs`, `Core.cs`, `Car.cs`
  (`hasil-chatgpt/MidnightRush_Fixed/`) — panel eksklusif CanvasGroup +
  latar fullscreen Mobil/Garasi, showroom framing/skala, StartRace berpenjaga
  try/catch + log, deteksi material cat fleksibel, normalisasi indeks save.
- **Lovable**: `Track.cs`, `BuildSetup.cs` (`hasil-lovable/`) — pengaman
  indeks/NaN spline, versi 0.1.1 code 2, link.xml anti-stripping,
  diagnostik input handler.
- Asli v0.1.0 di-backup ke `backup-v0.1.0/` sebelum ditimpa.
- Review diff: tidak ada fitur/save/gameplay dihapus, tidak ada package baru,
  tidak ada placeholder/low-poly baru.
- Konflik integrasi yang kuselesaikan seminimal mungkin (1 baris):
  ChatGPT menulis `spline.Pts.Count`, padahal `Pts` adalah `Vector3[]`
  di Track.cs Lovable → diganti `spline.Pts.Length` (error CS1061 terbukti
  di kompilasi pertama).

## AKAR BUG SEBENARNYA (temuan integrasi, terbukti dari isi APK v0.1.0)
Semua material game dibuat runtime via
`Shader.Find("Universal Render Pipeline/Lit")` / `".../Unlit"` (Core.cs,
Game.cs), tapi tidak ada material/scene yang mereferensikan kedua shader itu,
sehingga Unity membuangnya dari build. Bukti: daftar shader di
`globalgamemanagers` APK v0.1.0 tidak memuat URP Lit/Unlit (hanya
`Shader Graphs/glTF-pbrMetallicRoughness` + Hidden URP). Di HP
`Shader.Find` mengembalikan null → `new Material(null)` throw →
`Bootstrap.Awake` berhenti sebelum `Show(Splash)` (semua panel bertumpuk =
bug 2, showroom kosong = bug 3) dan `StartRace` throw sebelum
`Show(Balap)` (balap tidak pernah mulai = bug 1).
Perbaikan integrasi di `BuildSetup.EnsureRuntimeShaders()`: kedua shader
dipaksa masuk Always Included Shaders. Log build: `MR_SHADER_KEPT` ×2,
dan APK v0.1.1 terverifikasi memuat `Universal Render Pipeline/Lit` +
`Universal Render Pipeline/Unlit` di globalgamemanagers.

## Temuan input handler (petunjuk Lovable)
`activeInputHandler: 2` = **Both** (log build `MR_INPUT_HANDLER Both`).
Kode memakai `UnityEngine.Input` lama + `StandaloneInputModule` — cocok,
tidak mismatch, tidak diubah. Hipotesis Lovable tereliminasi dengan bukti.

## Typo "Selmbang"
Teks di kode memang sudah benar: `"Seimbang • RWD • Turbo"` (Game.cs
BuildMobil, asli maupun hasil ChatGPT). Font `LegacyRuntime.ttf`
BoldAndItalic ukuran 30 — huruf "i" miring tebal di layar HP terbaca
seperti "l" pada video. Bukan typo kode; tidak diubah.

## Bukti uji
- Kompilasi bersih errors=0 (setelah fix 1 baris konflik di atas).
- `FlowTest.Run` (harness editor baru `Assets/Editor/FlowTest.cs`,
  editor-only, tidak ikut APK) — alur persis yang gagal di HP, wiring UI
  yang sama, klik tombol sungguhan via `Button.onClick`:
  Splash 1 panel → Menu 1 panel → MULAI BALAP → Panel_Mobil saja
  (menu tidak tumpang tindih) → GUNAKAN MOBIL → Panel_Balap,
  fase Countdown countdownT=3,6, playerRig+trackRoot aktif,
  gas 0→142 km/jam → Menu → GARASI 1 panel → ganti cat paintIndex 0→1,
  showCar+showroom aktif → BALAP SEKARANG → Panel_Balap Countdown lagi.
  31 tombol semua interactable + targetGraphic. **FLOW_ALL_OK** (24 PASS).
- `BuildSetup.SimTest` lama tetap lolos: trek 1.312,2 m, akselerasi
  197 km/jam, drift skor 68, nitro 184→281 km/jam, AI 2 lap 64,4 dtk,
  autopilot 1 lap 33,0 dtk, save round-trip OK. **SIM_ALL_OK**.
- Build: `MR_BUILD result=Succeeded errors=0`, 2 mnt 21 dtk (build kedua).

## Signing — jujur, TIDAK sama dengan v0.1.0 (mustahil)
v0.1.0 ditandatangani debug keystore ephemeral yang sudah hilang:
sertifikat v0.1.0 `ba62887f…`, build pertama v0.1.1 `eac002a7…`, dan
sertifikat APK Karawang antar-build juga selalu beda — kunci lama tidak
bisa direproduksi. **Idin harus uninstall v0.1.0 sekali** sebelum install
v0.1.1 (save koin/cat v0.1.0 ikut hilang). Mulai v0.1.1 dipakai keystore
permanen `signing/midnight-rush.keystore` (alias midnightrush, password di
`signing/password.txt` chmod 600) — sertifikat APK
`f9cef686ac4ee452b809c86aaeb9b0135a980f7ecd126510c12f52cb92b67aeb`
terverifikasi sama persis dengan keystore itu, jadi semua versi
berikutnya bisa menimpa tanpa uninstall.

## Minus jujur yang masih ada
- Belum diuji di HP fisik; FPS/rasa kontrol menunggu vonis Idin.
  Bukti shader + alur UI di atas kuat, tapi bukan pengganti tes HP.
- `FlowTest` jalan di editor; perilaku raycast sentuh asli di HP
  (multi-touch) belum terverifikasi ulang.
- Lisensi Unity Personal slip tiap beberapa run; di-re-aktivasi gratis
  yang sama sebelum build (tanpa kartu/Pro).
- 5 kelas mobil, 3 arena, mode Drift/Polisi/Duel, upgrade: tetap SEGERA.
