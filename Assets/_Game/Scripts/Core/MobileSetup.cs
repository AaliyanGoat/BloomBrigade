using UnityEngine;

// Phone settings that must be set before the first scene:
// - Android runs games at 30 FPS unless asked, so ask for 60 (smoother swarms and dragging).
// - The screen must not dim and lock in the middle of a level.
// On PC nothing changes (V-Sync already matches the monitor).
public static class MobileSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        if (!Application.isMobilePlatform) return;
        QualitySettings.vSyncCount = 0;          // on phones targetFrameRate only works with V-Sync off
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
