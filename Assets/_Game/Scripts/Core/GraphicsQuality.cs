using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Settings > Graphics: High or Low, saved.
// High = the "PC" quality level: soft 4K shadows, ambient occlusion, MSAA, full resolution and depth blur.
// Low  = the "Mobile" quality level: hard low-res shadows, no ambient occlusion, less MSAA, 80% resolution,
//        and no depth blur. Outlines and trails stay on, because they keep bees and wasps easy to see.
public static class GraphicsQuality
{
    // Until the player picks one in Settings: High on PC, Low on phones (most phones are too slow for the PC level).
    public static bool High => SaveSystem.Data.graphicsChosen ? SaveSystem.Data.highGraphics : !Application.isMobilePlatform;

    public static void Set(bool high)
    {
        SaveSystem.Data.graphicsChosen = true;
        SaveSystem.Data.highGraphics = high;
        SaveSystem.Save();
        Apply();
    }

    // Applied once when the game starts, and the scene part again after every scene load.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        Apply();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToScene();

    public static void Apply()
    {
        int level = FindLevel(High ? "PC" : "Mobile");
        if (level >= 0 && QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
        ApplyToScene();
    }

    // Depth blur lives in the battle's post-processing profile (a per-play copy, so the asset is never changed).
    private static void ApplyToScene()
    {
        var volume = Object.FindAnyObjectByType<Volume>();
        if (volume != null && volume.profile.TryGet(out DepthOfField blur)) blur.active = High;
    }

    private static int FindLevel(string name)
    {
        string[] names = QualitySettings.names;
        for (int i = 0; i < names.Length; i++) if (names[i] == name) return i;
        return -1;
    }
}
