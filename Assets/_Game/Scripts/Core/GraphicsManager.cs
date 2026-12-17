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

    // The installed phone app (not a browser on a phone): it gets the benchmark, the frame cap and the screen mode.
    public static bool IsPhoneApp => Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer;
    public static GraphicsTier AutoTier => IsPhoneApp ? GraphicsTier.Low : Application.platform == RuntimePlatform.WebGLPlayer ? GraphicsTier.Medium : GraphicsTier.High;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        var go = new GameObject("GraphicsManager");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<GraphicsManager>();
        int saved = SaveSystem.Data.graphicsTier;
        // First launch: Low on phones until the auto-detect benchmark runs; Medium in a browser; High on PC.
        Tier = saved >= 0 ? (GraphicsTier)saved : AutoTier;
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
        if (IsPhoneApp)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFps[level];
            SetScreenMode(Tier);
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
            float share;
            if (n.StartsWith("Grass_") || n.StartsWith("Clover_") || n.StartsWith("Plant_")) share = GrassShare[t];
            else if (n.StartsWith("Flower_") || n.StartsWith("Bush_") || n.StartsWith("Mushroom_")) share = Tier == GraphicsTier.Lowest ? 0.5f : 1f;
            else continue;
            Vector3 pos = part.transform.position;
            float hash = Mathf.Abs(Mathf.Sin(pos.x * 12.9898f + pos.z * 78.233f) * 43758.5453f) % 1f;
            part.gameObject.SetActive(hash < share);
        }

        // Lowest: the big matte surfaces (meadow, lane floor) skip the shine and sky-reflection maths,
        // which they barely show (smoothness ~0.05) but which run on most pixels of the screen.
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (r.lightmapIndex >= 0 && r.lightmapIndex < 65534) continue;
            Bounds b = r.bounds;
            if (b.size.x * b.size.z < 150f || r.GetComponent<BakedSceneryPart>() != null) continue;
            if (!groundOriginals.TryGetValue(r, out Material[] orig)) groundOriginals[r] = orig = r.sharedMaterials;
            if (Tier != GraphicsTier.Lowest) { r.sharedMaterials = orig; continue; }
            var mats = new Material[orig.Length];
            for (int i = 0; i < orig.Length; i++) mats[i] = PlainGround(orig[i]);
            r.sharedMaterials = mats;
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
    private readonly Dictionary<MeshRenderer, Material[]> groundOriginals = new Dictionary<MeshRenderer, Material[]>();
    private static readonly Dictionary<Material, Material> plainGround = new Dictionary<Material, Material>();

    private static Material PlainGround(Material src)
    {
        if (src == null || src.shader == null || src.shader.name != "Universal Render Pipeline/Lit") return src;
        if (plainGround.TryGetValue(src, out Material m) && m != null) return m;
        // Saved copies (Resources/<name>_Plain) make sure the phone build keeps these shader versions.
        Material saved = Resources.Load<Material>(src.name + "_Plain");
        if (saved != null) { plainGround[src] = saved; return saved; }
        m = new Material(src) { name = src.name + "_Plain" };
        m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        m.SetFloat("_ReceiveShadows", 0f); m.EnableKeyword("_RECEIVE_SHADOWS_OFF");
        plainGround[src] = m;
        return m;
    }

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

    // Lowest: render scale 0.75-1.0 of its 2/3-size screen (0.5-0.67 of the full screen), lowered below 57 FPS.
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
        if (fps < 57f && dynScale > 0.75f) dynScale = Mathf.Max(0.75f, dynScale - 0.05f);
        else if (smoothWindows >= 3 && dynScale < 1f) { dynScale = Mathf.Min(1f, dynScale + 0.05f); smoothWindows = 0; }
        if (!Mathf.Approximately(urp.renderScale, dynScale)) urp.renderScale = dynScale;
    }

    // The screen mode, on phones:
    // - 60 Hz: phones with a 90 or 120 Hz screen cannot show a steady 60 or 30 FPS (frames land on 11 ms
    //   steps, so 60 FPS becomes a 1-2 step stutter), so ask for the phone's 60 Hz mode.
    // - Lowest draws into a 2/3-size screen (e.g. 720x1600 on a 1080x2400 phone); the phone's display chip
    //   stretches it for free. The game picture is the same size as before (render scale 0.75-1.0 of it =
    //   0.5-0.67 of the full screen), but the HUD, the final copy and the hand-over to the screen cost
    //   less than half, and at render scale 1.0 the final copy is skipped altogether.
    private static int nativeW, nativeH;
    private static void SetScreenMode(GraphicsTier tier)
    {
        if (nativeW == 0)
        {
            nativeW = Display.main.systemWidth; nativeH = Display.main.systemHeight;   // the panel's real size
            if ((nativeH > nativeW) != (Screen.height > Screen.width)) { int s = nativeW; nativeW = nativeH; nativeH = s; }   // match the game's orientation
        }
        if (nativeW <= 0 || nativeH <= 0) return;
        int w = nativeW, h = nativeH;
        if (tier == GraphicsTier.Lowest) { w = nativeW * 2 / 3; h = nativeH * 2 / 3; }
        RefreshRate rate = Screen.currentResolution.refreshRateRatio;
        foreach (Resolution r in Screen.resolutions)
            if (System.Math.Abs(r.refreshRateRatio.value - 60.0) < 1.0) { rate = r.refreshRateRatio; break; }
        bool sameRate = System.Math.Abs(Screen.currentResolution.refreshRateRatio.value - rate.value) < 1.0;
        if (Screen.width != w || Screen.height != h || !sameRate) Screen.SetResolution(w, h, Screen.fullScreenMode, rate);
    }
}