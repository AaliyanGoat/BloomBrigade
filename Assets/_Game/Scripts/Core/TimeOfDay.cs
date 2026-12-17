using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// A time of day: sky, sun colour, strength and angle, ambient light and a little haze.
// One asset each for Morning, Noon, Sunset and Night; every level points to one, so the 15 levels
// move through a day (morning -> noon -> sunset -> night). Edit the assets to change the mood.
[CreateAssetMenu(fileName = "TimeOfDay", menuName = "Bloom Brigade/Time Of Day")]
public class TimeOfDay : ScriptableObject
{
    public bool isNight;                                 // no butterflies or birds at night
    public Material skybox;
    public Color sunColor = Color.white;
    public float sunIntensity = 1.25f;
    [Range(5f, 90f)] public float sunElevation = 50f;   // degrees above the horizon (low = long shadows)
    public float sunYaw = 325f;                          // compass direction the light comes from
    [Range(0f, 2f)] public float ambientIntensity = 1f;
    public bool fog;
    public Color fogColor = new Color(0.8f, 0.85f, 0.9f);
    public float fogDensity = 0.004f;
    public Color colorFilter = Color.white;              // tints the whole picture (white = no tint)

    // Light the scene with this time of day.
    public void Apply()
    {
        if (skybox != null) RenderSettings.skybox = skybox;
        RenderSettings.ambientIntensity = ambientIntensity;
        RenderSettings.fog = fog;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = fogDensity;
        var volume = Object.FindAnyObjectByType<Volume>();   // its profile is a per-play copy, so the asset is never changed
        if (volume != null && volume.profile.TryGet(out ColorAdjustments color)) { color.colorFilter.overrideState = true; color.colorFilter.value = colorFilter; }
        Light sun = RenderSettings.sun;
        if (sun != null)
        {
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            sun.transform.rotation = Quaternion.Euler(sunElevation, sunYaw, 0f);
        }
        // The scene has baked lighting, which stores the sky's ambient light from its last bake.
        // Recompute it from this sky, so the live-lit ground, bees and wasps get this time of day's ambient.
        DynamicGI.UpdateEnvironment();
    }
}
