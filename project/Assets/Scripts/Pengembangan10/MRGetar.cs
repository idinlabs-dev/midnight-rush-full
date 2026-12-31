// =============================================================================
//  Pengembangan 10 (G4): getaran pendek — hanya benturan & awal nitro.
// =============================================================================
using System;
using UnityEngine;

namespace MidnightRush
{
    public static class MRGetar
    {
        static float terakhir = -10f;

        public static void Getar(int milidetik)
        {
            var k = MRKenyamanan.Data;
            if (k == null || !MRKenyamanan.BolehGetar(k.haptic, Time.unscaledTime, terakhir)) return;
            terakhir = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                using (var versi = new AndroidJavaClass("android.os.Build$VERSION"))
                {
                    if (versi.GetStatic<int>("SDK_INT") >= 26)
                        using (var fx = new AndroidJavaClass("android.os.VibrationEffect"))
                        using (var satu = fx.CallStatic<AndroidJavaObject>("createOneShot", (long)milidetik, -1))
                            vib.Call("vibrate", satu);
                    else vib.Call("vibrate", (long)milidetik);
                }
            }
            catch (Exception e)
            {
                // referensi Handheld.Vibrate juga membuat Unity menambahkan izin VIBRATE
                Debug.LogWarning("[MR_P10] getar: " + e.Message);
                Handheld.Vibrate();
            }
#endif
        }
    }
}
