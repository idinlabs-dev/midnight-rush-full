using System.Collections.Generic;
using UnityEngine;

namespace MidnightRush
{
    // Pemutar sound pack + suara narator user (Resources/Audio).
    // v0.8.0: audio beneran disambungkan ke kejadian game (UI, countdown,
    // mesin, drift, nitro, tabrakan, garasi, finis, narator arena/juara).
    // Perbaikan akar masalah v0.7.0 (audio tidak bunyi di HP):
    // - semua klip di-preload + LoadAudioData() saat boot (sebelumnya
    //   preloadAudioData=0, PlayOneShot pertama bisa jatuh sebelum klip
    //   selesai dimuat), meta import juga diset preloadAudioData=1;
    // - AudioListener dipastikan ada & tunggal, volume listener dipaksa 1;
    // - semua AudioSource 2D (spatialBlend=0), volume 1, tidak mute.
    public class MRAudioPack : MonoBehaviour
    {
        static MRAudioPack instance;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource sfx, voice;
        AudioSource engIdle, engMid, engHigh, nitroLoop, screech, scrape, siren;
        readonly Queue<AudioClip> voiceQueue = new Queue<AudioClip>();
        bool racing;
        int lastArenaVoice = -1;
        float lastArenaVoiceAt = -99f;
        int lastGear;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("MRAudioPack");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MRAudioPack>();
        }

        static MRAudioPack I { get { if (instance == null) Boot(); return instance; } }

        AudioSource MakeSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.volume = loop ? 0f : 1f;
            s.mute = false;
            s.spatialBlend = 0f; // 2D: tidak tergantung jarak ke listener
            s.priority = 32;
            return s;
        }

        void Awake()
        {
            AudioListener.volume = 1f;
            AudioListener.pause = false;
            EnsureListener();

            // Preload SEMUA klip pack + narator sekarang juga.
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio"))
            {
                if (clip == null) continue;
                clip.LoadAudioData();
                clips[clip.name] = clip;
            }
            Debug.Log($"[MR_AUDIO] klip ter-preload: {clips.Count}");

            sfx = MakeSource(false);
            voice = MakeSource(false);
            engIdle = MakeLoop("engine_idle_loop");
            engMid = MakeLoop("engine_mid_loop");
            engHigh = MakeLoop("engine_high_loop");
            nitroLoop = MakeLoop("nitro_loop");
            screech = MakeLoop("tire_screech_loop");
            scrape = MakeLoop("wall_scrape_loop");
            siren = MakeLoop("police_siren_loop");

            // Gerbang C: sambungkan hook kejaran user ke sound pack.
            MRAudioKejaran.Sirine = SirenSet;
            MRAudioKejaran.Terdeteksi = PoliceDetected;
            MRAudioKejaran.Lolos = Evaded;
            MRAudioKejaran.Tertangkap = Busted;

            Invoke(nameof(PlayIntro), 0.8f);
        }

        AudioSource MakeLoop(string clipName)
        {
            var s = MakeSource(true);
            if (clips.TryGetValue(clipName, out var c)) s.clip = c;
            return s;
        }

        static void EnsureListener()
        {
            var listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
            AudioListener keep = null;
            foreach (var l in listeners)
                if (l != null && l.gameObject.CompareTag("MainCamera")) keep = l;
            if (keep == null && listeners.Length > 0) keep = listeners[0];
            if (keep == null)
            {
                var cam = Camera.main;
                if (cam != null) keep = cam.gameObject.AddComponent<AudioListener>();
            }
            foreach (var l in listeners)
                if (l != null && l != keep) l.enabled = false;
            if (keep != null) keep.enabled = true;
        }

        void Update()
        {
            if (voice != null && !voice.isPlaying && voiceQueue.Count > 0)
            {
                voice.clip = voiceQueue.Dequeue();
                voice.volume = 1f;
                voice.Play();
            }
        }

        AudioClip Get(string name)
        {
            if (clips.TryGetValue(name, out var c) && c != null) return c;
            Debug.LogWarning("[MR_AUDIO] klip tidak ketemu: " + name);
            return null;
        }

        void OneShot(string name, float volume = 0.9f)
        {
            var c = Get(name);
            if (c != null && sfx != null) sfx.PlayOneShot(c, Mathf.Clamp01(volume));
        }

        void Voice(string name, bool interrupt = false)
        {
            var c = Get(name);
            if (c == null || voice == null) return;
            if (interrupt || !voice.isPlaying)
            {
                voiceQueue.Clear();
                voice.Stop();
                voice.clip = c;
                voice.volume = 1f;
                voice.Play();
            }
            else voiceQueue.Enqueue(c);
        }

        // ---------- API kejadian ----------
        void PlayIntro() => Voice("midnight_rush_by_idin_iskandar_9_pous", interrupt: true);
        public static void Intro() => I.PlayIntro();

        public static void UiClick() => I.OneShot("ui_click", 0.8f);
        public static void UiBack() => I.OneShot("ui_back", 0.8f);
        public static void UiSelect() => I.OneShot("ui_select_car", 0.9f);
        public static void UiLocked() => I.OneShot("ui_locked", 0.9f);
        public static void UiPurchase() => I.OneShot("ui_purchase_unlock", 0.9f);

        public static void Garage()
        {
            I.OneShot("garage_door_open", 0.7f);
            I.Voice("Selamat_datang_di_ruang_modifikasi_mobil_6_pk9r");
        }

        // Narator arena: 0 Kota Neon, 1 Jalan Tol (tidak ada file narator),
        // 2 Pegunungan, 3 Ngarai Gurun, 4 Cikampek-Purwakarta.
        public static void ArenaVoice(int arenaIdx)
        {
            var i = I;
            if (i.lastArenaVoice == arenaIdx && Time.time - i.lastArenaVoiceAt < 15f) return;
            string name = arenaIdx switch
            {
                0 => "Bersiaplah_untuk_balap_di_arena_kota_neon_3_a5o2",
                2 => "Bersiaplah_untuk_balap_di_arena_pegunungan_5_a832",
                3 => "Bersiaplah_untuk_balap_di_arena_ngarai_gurun_1_4h9s",
                4 => "Bersiaplah_untuk_balap_di_arena_cikampek-purwakarta_4_tpt2",
                _ => null,
            };
            if (name == null) return;
            i.lastArenaVoice = arenaIdx;
            i.lastArenaVoiceAt = Time.time;
            i.Voice(name);
        }

        public static void CountdownStart()
        {
            // narator "3,2,1,Go" (3,16 dtk) pas dengan countdown 3,6 dtk
            I.Voice("321Go_2_hmwv", interrupt: true);
        }
        public static void CountdownBeep() => I.OneShot("race_countdown_beep", 0.8f);
        public static void CountdownGo() => I.OneShot("race_countdown_go", 1f);

        public static void RaceStart()
        {
            var i = I;
            i.racing = true;
            i.lastGear = 0;
            foreach (var s in new[] { i.engIdle, i.engMid, i.engHigh, i.nitroLoop, i.screech, i.scrape })
                if (s != null && s.clip != null && !s.isPlaying) s.Play();
        }

        public static void RaceStop()
        {
            var i = I;
            i.racing = false;
            foreach (var s in new[] { i.engIdle, i.engMid, i.engHigh, i.nitroLoop, i.screech, i.scrape, i.siren })
                if (s != null) { s.volume = 0f; s.Stop(); }
        }

        public static void SetRacePaused(bool paused)
        {
            var i = I;
            foreach (var s in new[] { i.engIdle, i.engMid, i.engHigh, i.nitroLoop, i.screech, i.scrape, i.siren })
            {
                if (s == null) continue;
                if (paused) s.Pause();
                else if (i.racing && s.clip != null) s.UnPause();
            }
        }

        // Dipanggil tiap frame balap dari Game.UpdateAudio.
        public static void UpdateVehicle(float rpm01, float throttle, float brake,
            float speedKmh, bool drifting, bool nitro, bool touchingWall)
        {
            var i = I;
            if (!i.racing) return;
            float rpm = Mathf.Clamp01(rpm01);
            // mesin 3 layer crossfade + pitch mengikuti kecepatan/gas
            float pitch = 0.85f + rpm * 0.5f + throttle * 0.08f + (nitro ? 0.12f : 0f);
            SetLoop(i.engIdle, Mathf.Clamp01(1f - rpm * 2.2f) * 0.55f, pitch);
            SetLoop(i.engMid, Mathf.Clamp01(1f - Mathf.Abs(rpm - 0.5f) * 2.4f) * 0.55f, pitch);
            SetLoop(i.engHigh, Mathf.Clamp01((rpm - 0.55f) * 2.4f) * 0.6f, pitch);
            SetLoop(i.nitroLoop, nitro ? 0.75f : 0f, 1f);
            bool screeching = drifting || (brake > 0.5f && speedKmh > 55f);
            SetLoop(i.screech, screeching ? 0.65f : 0f, 0.9f + rpm * 0.3f);
            SetLoop(i.scrape, touchingWall && speedKmh > 18f ? 0.55f : 0f, 1f);

            int gear = rpm < 0.35f ? 0 : rpm < 0.55f ? 1 : rpm < 0.75f ? 2 : rpm < 0.9f ? 3 : 4;
            if (gear > i.lastGear && throttle > 0.3f) i.OneShot("gear_shift_upshift", 0.5f);
            i.lastGear = gear;
        }

        static void SetLoop(AudioSource s, float volume, float pitch)
        {
            if (s == null) return;
            s.volume = Mathf.Clamp01(volume);
            s.pitch = pitch;
        }

        public static void NitroIgnite() => I.OneShot("nitro_ignite", 0.9f);

        public static void Crash(float impact01)
        {
            float v = Mathf.Clamp01(impact01);
            I.OneShot(v > 0.45f ? "collision_heavy" : "collision_light", 0.35f + v * 0.65f);
        }

        public static void Finish(int position)
        {
            RaceStop();
            if (position == 1)
            {
                I.OneShot("race_finish_win", 1f);
                I.Voice("selamatandajuarapertama_7_mkta");
            }
            else I.OneShot("race_finish_lose", 0.9f);
            I.OneShot("bounty_gain", 0.8f); // hadiah koin finis
        }

        // Polisi/heat Gerbang C: disambungkan ke MRAudioKejaran di Awake.
        public static void SirenSet(bool nyala)
        {
            var i = I;
            if (i.siren == null || i.siren.clip == null) return;
            if (nyala) { if (!i.siren.isPlaying) i.siren.Play(); SetLoop(i.siren, 0.6f, 1f); }
            else { i.siren.volume = 0f; i.siren.Stop(); }
        }
        public static void PoliceDetected()
        {
            HeatUp();
            I.Voice("anda_dikepung_polisi_8_r5yt");
        }
        public static void PoliceChaseStart()
        {
            var i = I;
            if (i.siren != null && i.siren.clip != null && !i.siren.isPlaying) i.siren.Play();
            SetLoop(i.siren, 0.6f, 1f);
            i.Voice("anda_dikepung_polisi_8_r5yt");
        }
        public static void HeatUp() => I.OneShot("heat_up_alert", 0.9f);
        public static void Busted() { RaceStop(); I.OneShot("busted_sting", 1f); }
        public static void Evaded()
        {
            var i = I;
            if (i.siren != null) { i.siren.volume = 0f; i.siren.Stop(); }
            i.OneShot("evaded_chime", 0.9f);
            i.OneShot("bounty_gain", 0.8f);
        }
        public static void BountyGain() => I.OneShot("bounty_gain", 0.8f);
        public static void RivalSting() => I.OneShot("cutscene_rival_sting", 0.8f);

        // Kompatibilitas API lama: Play("UI/ui_click") / Play("suara/...").
        public static void Play(string path, float volume = 0.8f)
        {
            string name = path.Substring(path.LastIndexOf('/') + 1);
            I.OneShot(name, volume);
        }
    }
}
