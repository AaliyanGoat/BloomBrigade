using UnityEngine;

// Short phone vibrations for the big moments (Queen launch, nest destroyed, hive hit...).
// Settings > Vibration turns them off. Does nothing on PC.
// Android: a short VibrationEffect pulse (Handheld.Vibrate is always about half a second, too long).
public static class Haptics
{
    public static bool On => SaveSystem.Data.vibration;

    private static float nextAllowed;   // stops buzzing non-stop when many things happen at once

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject vibrator;
    private static int sdk;

    private static AndroidJavaObject Vibrator
    {
        get
        {
            if (vibrator != null) return vibrator;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            using (var version = new AndroidJavaClass("android.os.Build$VERSION")) sdk = version.GetStatic<int>("SDK_INT");
            return vibrator;
        }
    }
#endif

    // Light = 25 ms tick, Medium = 45 ms, Heavy = 90 ms thump.
    public static void Light() => Pulse(25, 0.08f);
    public static void Medium() => Pulse(45, 0.12f);
    public static void Heavy() => Pulse(90, 0.25f);

    private static void Pulse(long ms, float gap)
    {
        if (!On || Time.unscaledTime < nextAllowed) return;
        nextAllowed = Time.unscaledTime + gap;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            var v = Vibrator;
            if (v == null) return;
            if (sdk >= 26)
            {
                using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                using (var shot = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, -1))   // -1 = default strength
                    v.Call("vibrate", shot);
            }
            else v.Call("vibrate", ms);
        }
        catch (System.Exception) { Handheld.Vibrate(); }
#elif UNITY_IOS && !UNITY_EDITOR
        Handheld.Vibrate();
#endif
    }

#if UNITY_ANDROID
    // Never called; it only makes Unity add the VIBRATE permission to the Android build.
    private static void KeepPermission() => Handheld.Vibrate();
#endif
}
