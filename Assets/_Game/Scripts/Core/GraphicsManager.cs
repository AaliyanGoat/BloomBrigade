using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public enum GraphicsTier { Lowest = 0, Low = 1, Medium = 2, High = 3 }

// Four graphics tiers (Settings > Graphics). Only visuals change between tiers: gameplay (bee counts,
// speeds, collisions, difficulty) is identical in all of them.
//   High   - the full look (render scale 1, MSAA 4x, soft shadows, ambient occlusion, all post, all trails).
//   Medium - mid-range phones, 60 FPS: scale 0.85, one shadow cascade, bloom at half size, trails on near bees.
//   Low    - steady 30 FPS on entry phones: scale 0.75, baked shadows + copied unit shadows, quarter bloom.
//   Lowest - 60 FPS on entry phones: scale 0.5-0.7 (adapts), no MSAA/HDR/post/outlines/trails, less grass.
// Render scale, MSAA, HDR, shadows, mesh LOD and texture size come from the tier's quality level
// (Project Settings > Quality); everything else is applied here, on every scene load and on every change.
public class GraphicsManager : MonoBehaviour
{
    public static GraphicsManager Instance { get; private set; }
    public static GraphicsTier Tier { get; private set; } = GraphicsTier.High;
    public static bool Auto => SaveSystem.Data.graphicsAuto;
    public static event Action<GraphicsTier> OnTierChanged;

    public static readonly string[] Descriptions =
    {
        "Lowest - smoothest, 60 FPS on most phones",
        "Low - steady 30 FPS, glow and outlines on",
        "Medium - 60 FPS on mid-range phones, real-time shadows",
        "High - the full look, for powerful phones and PCs"
    };

    // Per tier: target FPS, bee trails allowed, grass kept, particles kept, bloom scale, depth blur.
    private static readonly int[] TargetFps = { 60, 30, 60, 60 };
    private static readonly int[] TrailBudget = { 0, 20, 80, int.MaxValue };
    private static readonly float[] GrassShare = { 0.25f, 0.5f, 0.75f, 1f };
    private static readonly float[] ParticleShare = { 0.25f, 0.5f, 0.75f, 1f };

    private readonly Dictionary<ParticleSystem, (float rate, int max)> particleOriginals = new Dictionary<ParticleSystem, (float, int)>();
    private float bloomIntensity = -1f;
    private BeeSpawner bees;
    private float nextTrailPick;
    private readonly List<Bee> trailSort = new List<Bee>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        var go = new GameObject("GraphicsManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GraphicsManager>();
        int saved = SaveSystem.Data.graphicsTier;
        // First launch: Low on phones until the auto-detect benchmark runs; High on PC.
        Tier = saved >= 0 ? (GraphicsTier)saved : (Application.isMobilePlatform ? GraphicsTier.Low : GraphicsTier.High);
        Instance.ApplyQuality();
        SceneManager.sceneLoaded += (s, m) => Instance.StartCoroutine(Instance.ApplyToSceneNextFrame());
    }

    // Choose a tier from Settings (auto = false) or from the benchmark (auto = true).
    public static void Set(GraphicsTier tier, bool auto)
    {
        Tier = tier;
        SaveSystem.Data.graphicsTier = (int)tier;
        SaveSystem.Data.graphicsAuto = auto;
        SaveSystem.Save();
        Instance.ApplyQuality();
        Instance.ApplyToScene();
        OnTierChanged?.Invoke(tier);
    }

    // Used by the benchmark: try a tier without saving it.
    public static void Preview(GraphicsTier tier)
    {
        Tier = tier;
        Instance.ApplyQuality();
        Instance.ApplyToScene();
    }

    private void ApplyQuality()
    {
        int level = (int)Tier;
        if (level < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != level) QualitySettings.SetQualityLevel(level, true);
        if (Application.isMobilePlatform)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps[level];
            UseSixtyHzDisplay();
        }
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp != null) dynScale = urp.renderScale;
    }

    private IEnumerator ApplyToSceneNextFrame()
    {
        yield return null;   // march levels copy the decor up the lane in Start
        ApplyToScene();
    }

    private void ApplyToScene()
    {
        int t = (int)Tier;
        // Post-processing: none on Lowest; bloom smaller on Low/Medium; depth blur on High only.
        Camera cam = Camera.main;
        if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = Tier != GraphicsTier.Lowest;
        var volume = FindAnyObjectByType<Volume>();
        if (volume != null)
        {
            VolumeProfile p = volume.profile;   // a per-play copy: the asset is never changed
            if (p.TryGet(out DepthOfField blur)) blur.active = Tier == GraphicsTier.High;
            if (p.TryGet(out Bloom bloom))
            {
                if (p != bloomProfile) { bloomIntensity = bloom.intensity.value; bloomProfile = p; }   // first time we see this scene's profile
                bloom.downscale.overrideState = true;
                bloom.downscale.value = Tier == GraphicsTier.Low ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half;
                bloom.intensity.value = Tier == GraphicsTier.Low ? bloomIntensity * 0.8f : bloomIntensity;
            }
        }

        // Grass and flower clumps: keep a fixed share, picked by position so the same ones stay.
        foreach (BakedSceneryPart part in FindObjectsByType<BakedSceneryPart>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string n = part.name;
            if (!(n.StartsWith("Grass_") || n.StartsWith("Clover_") || n.StartsWith("Plant_"))) continue;
            Vector3 pos = part.transform.position;
            float hash = Mathf.Abs(Mathf.Sin(pos.x * 12.9898f + pos.z * 78.233f) * 43758.5453f) % 1f;
            part.gameObject.SetActive(hash < GrassShare[t]);
        }

        // Particles: fewer on lower tiers (originals remembered, so going back up restores them).
        foreach (ParticleSystem ps in FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var main = ps.main; var emission = ps.emission;
            if (!particleOriginals.TryGetValue(ps, out var o)) particleOriginals[ps] = o = (emission.rateOverTimeMultiplier, main.maxParticles);
            emission.rateOverTimeMultiplier = o.rate * ParticleShare[t];
            main.maxParticles = Mathf.Max(1, Mathf.CeilToInt(o.max * ParticleShare[t]));
        }

        bees = FindAnyObjectByType<BeeSpawner>();
        nextTrailPick = 0f;
        lastWindow = 0f; windowFrames = 0;
    }

    private VolumeProfile bloomProfile;

    // ---------- every frame: bee trail budget and Lowest's dynamic resolution ----------
    private float dynScale = 1f, lastWindow;
    private int windowFrames, smoothWindows;

    private void LateUpdate()
    {
        TrailBudgetUpdate();
        if (Tier == GraphicsTier.Lowest) DynamicResolution();
    }

    // Only the bees nearest the camera (lowest on the screen) leave trails on the lower tiers.
    private void TrailBudgetUpdate()
    {
        if (bees == null || Time.unscaledTime < nextTrailPick) return;
        nextTrailPick = Time.unscaledTime + 0.2f;
        int budget = TrailBudget[(int)Tier];
        IReadOnlyList<Bee> list = bees.ActiveBees;
        if (budget >= list.Count) { for (int i = 0; i < list.Count; i++) list[i].SetTrailAllowed(true); return; }
        trailSort.Clear();
        for (int i = 0; i < list.Count; i++) trailSort.Add(list[i]);
        trailSort.Sort((a, b) => a.transform.position.z.CompareTo(b.transform.position.z));
        for (int i = 0; i < trailSort.Count; i++) trailSort[i].SetTrailAllowed(i < budget);
    }

    // Lowest: render scale between 0.5 and 0.7, lowered when the average drops below 55 FPS.
    private void DynamicResolution()
    {
        if (Application.isEditor) return;   // in the Editor this would change the settings asset for good
        windowFrames++;
        if (lastWindow == 0f) lastWindow = Time.unscaledTime;
        float span = Time.unscaledTime - lastWindow;
        if (span < 1f) return;
        float fps = windowFrames / span;
        windowFrames = 0; lastWindow = Time.unscaledTime;
        var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;
        // Down quickly when it struggles; up only after 3 smooth seconds in a row, so it does not flip back and forth
        // (each change rebuilds the screen buffers, which is a small hitch).
        smoothWindows = fps >= 59f ? smoothWindows + 1 : 0;
        if (fps < 52f && dynScale > 0.5f) dynScale = Mathf.Max(0.5f, dynScale - 0.05f);
        else if (smoothWindows >= 3 && dynScale < 0.7f) { dynScale = Mathf.Min(0.7f, dynScale + 0.05f); smoothWindows = 0; }
        if (!Mathf.Approximately(urp.renderScale, dynScale)) urp.renderScale = dynScale;
    }

    // Phones with a 90 or 120 Hz screen cannot show a steady 60 or 30 FPS: frames land on 11 ms steps,
    // so 60 FPS becomes a 1-2 step stutter. Ask the phone for its 60 Hz mode (same picture size) instead.
    private static bool sixtyHzDone;
    private static void UseSixtyHzDisplay()
    {
        if (sixtyHzDone) return;
        sixtyHzDone = true;
        Resolution cur = Screen.currentResolution;
        foreach (Resolution r in Screen.resolutions)
            if (r.width == cur.width && r.height == cur.height && System.Math.Abs(r.refreshRateRatio.value - 60.0) < 1.0)
            {
                if (System.Math.Abs(cur.refreshRateRatio.value - 60.0) >= 1.0) Screen.SetResolution(Screen.width, Screen.height, Screen.fullScreenMode, r.refreshRateRatio);
                return;
            }
    }}
