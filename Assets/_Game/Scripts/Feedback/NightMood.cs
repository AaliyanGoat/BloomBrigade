using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Night levels: the world goes dark, fireflies drift over the lane, the hive carries a warm lantern
// light, the nest glows red, and (through LevelLoader) every flower gives off a soft light.
// On day levels everything here stays switched off.
public class NightMood : MonoBehaviour
{
    [SerializeField] private GameObject[] nightObjects;   // fireflies, the hive's lantern light, the nest's red glow
    [SerializeField] private float ambientAtNight = 0.15f;
    [SerializeField] private float nightExposure = -1.1f;   // post-processing: the whole picture darker

    public void Apply(LevelData level)
    {
        foreach (GameObject o in nightObjects) o.SetActive(level.night);
        if (!level.night) return;
        RenderSettings.ambientIntensity = ambientAtNight;
        DynamicGI.UpdateEnvironment();   // ambient light from the darker setting (the scene is baked)
        // Darken the picture through the global Volume (the lights, fireflies and glows stay bright with Bloom).
        var volume = FindAnyObjectByType<Volume>();
        if (volume != null && volume.profile.TryGet(out ColorAdjustments color)) { color.postExposure.overrideState = true; color.postExposure.value = nightExposure; }
    }
}
