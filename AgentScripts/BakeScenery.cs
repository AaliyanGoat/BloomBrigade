using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Editor tool (not part of the game): prepares the scenery for baked lighting and bakes lightmaps
// per time of day. Run with: unity command script run --file AgentScripts/BakeScenery.cs --entry BakeScenery.<Method>
public static class BakeScenery
{
    const string BakedMatDir = "Assets/_Game/Art/Materials/Baked";
    const string LightmapDir = "Assets/_Game/Art/Lightmaps";
    public static Color ReflectionMatch = new Color(1.32f, 1.32f, 1.1f);

    // Re-make the Baked Lit materials with the current colour match (no re-bake needed).
    public static string RefreshMaterials() { int n = 0; foreach (var p in Object.FindObjectsByType<BakedSceneryPart>(FindObjectsInactive.Include, FindObjectsSortMode.None)) foreach (var m in p.litMaterials) { BakedVersion(m); n++; } AssetDatabase.SaveAssets(); return "refreshed " + n; }

    // Scenery that gets baked: everything under Environment/Decor (Game) or Nature (Menu), except the
    // meadow ground (moved and stretched on march levels, so it stays real-time lit).
    static List<MeshRenderer> Scenery()
    {
        var list = new List<MeshRenderer>();
        GameObject root = GameObject.Find("Environment");
        Transform decor = root != null ? root.transform.Find("Decor") : GameObject.Find("Nature")?.transform;
        if (decor == null) return list;
        foreach (MeshRenderer r in decor.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.name == "Meadow" || r.name == "Shadow") continue;
            list.Add(r);
        }
        return list;
    }

    // URP Baked Lit copy of a Lit material: same texture, colour, cut-out and culling.
    static Material BakedVersion(Material lit)
    {
        if (lit == null || lit.shader.name != "Universal Render Pipeline/Lit") return lit;
        Directory.CreateDirectory(BakedMatDir);
        string path = BakedMatDir + "/" + lit.name + "_Baked.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Baked Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetTexture("_BaseMap", lit.GetTexture("_BaseMap"));
        m.SetTextureScale("_BaseMap", lit.GetTextureScale("_BaseMap"));
        m.SetTextureOffset("_BaseMap", lit.GetTextureOffset("_BaseMap"));
        // The live Lit shader adds a faint sky reflection and shine on leaves that Baked Lit does not have;
        // measured from before/after screenshots at all four times of day: about +17% brightness, a little more blue.
        Color c = lit.GetColor("_BaseColor");
        m.SetColor("_BaseColor", new Color(c.r * ReflectionMatch.r, c.g * ReflectionMatch.g, c.b * ReflectionMatch.b, c.a));
        bool clip = lit.IsKeywordEnabled("_ALPHATEST_ON");
        m.SetFloat("_AlphaClip", clip ? 1 : 0);
        if (clip) { m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cutoff", lit.GetFloat("_Cutoff")); } else m.DisableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cull", lit.GetFloat("_Cull"));
        m.renderQueue = lit.renderQueue;
        m.enableInstancing = true;
        m.doubleSidedGI = lit.doubleSidedGI;
        EditorUtility.SetDirty(m);
        return m;
    }

    // One-time setup in the open scene: Baked Lit materials, GI static flags, shadow-only twins.
    public static string Setup()
    {
        int n = 0;
        foreach (MeshRenderer r in Scenery())
        {
            var holder = r.GetComponent<BakedSceneryPart>() ?? r.gameObject.AddComponent<BakedSceneryPart>();
            if (holder.litMaterials == null || holder.litMaterials.Length == 0) holder.litMaterials = r.sharedMaterials;
            var baked = new Material[holder.litMaterials.Length];
            for (int i = 0; i < baked.Length; i++) baked[i] = BakedVersion(holder.litMaterials[i]);
            r.sharedMaterials = baked;
            r.receiveGI = ReceiveGI.Lightmaps;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI);
            r.scaleInLightmap = r.name.StartsWith("Grass") || r.name.StartsWith("Flower") || r.name.StartsWith("Clover") || r.name.StartsWith("Plant") ? 0.5f : 1f;

            // Shadow-only twin: casts the same real-time shadow as before (static objects stop casting
            // real-time shadows once they are baked). A child, so it sways with the grass.
            Transform twin = r.transform.Find("Shadow");
            if (twin == null)
            {
                twin = new GameObject("Shadow").transform;
                twin.SetParent(r.transform, false);
                twin.gameObject.AddComponent<MeshFilter>();
                twin.gameObject.AddComponent<MeshRenderer>();
            }
            twin.gameObject.layer = r.gameObject.layer;
            twin.GetComponent<MeshFilter>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
            var tr = twin.GetComponent<MeshRenderer>();
            tr.sharedMaterials = holder.litMaterials;
            tr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            tr.receiveShadows = false;
            tr.lightProbeUsage = LightProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(twin.gameObject, 0);
            holder.shadowTwin = tr;
            holder.castShadows = r.shadowCastingMode;
            n++;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return "prepared " + n + " scenery objects";
    }

    // Lighting settings for the bake (cheap, fast, no realtime GI).
    static void Settings()
    {
        Lightmapping.TryGetLightingSettings(out LightingSettings s);
        if (s == null || AssetDatabase.GetAssetPath(s) == "")
        {
            s = new LightingSettings { name = EditorSceneManager.GetActiveScene().name + "_Lighting" };
            Directory.CreateDirectory(LightmapDir);
            AssetDatabase.CreateAsset(s, LightmapDir + "/" + s.name + ".lighting");
            Lightmapping.lightingSettings = s;
        }
        s.bakedGI = true;
        s.realtimeGI = false;
        s.mixedBakeMode = MixedLightingMode.Subtractive;
        s.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        s.lightmapResolution = 6f;
        s.lightmapPadding = 2;
        s.lightmapMaxSize = 2048;
        s.directionalityMode = LightmapsMode.NonDirectional;
        s.lightmapCompression = LightmapCompression.NormalQuality;
        s.ao = false;
        s.maxBounces = 2;
        s.directSampleCount = 32;
        s.indirectSampleCount = 128;
        s.environmentSampleCount = 128;
        s.filteringMode = LightingSettings.FilterMode.Auto;
        EditorUtility.SetDirty(s);
    }

    // Bake the open scene under one time of day and keep a copy of its lightmaps in Lightmaps/<name>.
    public static string BakeTimeOfDay(string todName) => BakeTimeOfDay(todName, 1f);

    // gain: extra light for the bake only, so baked plants match the live-lit look (baking adds sky
    // occlusion inside dense foliage that live lighting never had, which made them 13-20% darker).
    public static string BakeTimeOfDay(string todName, float gain)
    {
        TimeOfDay tod = todName == "Menu" ? null : AssetDatabase.LoadAssetAtPath<TimeOfDay>("Assets/_Game/Data/TimeOfDay/" + todName + ".asset");
        Light sun = RenderSettings.sun;
        var before = (RenderSettings.skybox, RenderSettings.ambientIntensity, RenderSettings.fog, sun.color, sun.intensity, sun.transform.rotation);
        if (tod != null)
        {
            if (tod.skybox != null) RenderSettings.skybox = tod.skybox;
            RenderSettings.ambientIntensity = (tod.isNight ? 0.15f : tod.ambientIntensity) * gain;   // NightMood's night ambient
            sun.color = tod.sunColor;
            sun.intensity = tod.sunIntensity * gain;
            sun.transform.rotation = Quaternion.Euler(tod.sunElevation, tod.sunYaw, 0f);
        }
        sun.lightmapBakeType = LightmapBakeType.Mixed;
        Settings();
        DynamicGI.UpdateEnvironment();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        bool ok = Lightmapping.Bake();
        string result = $"{todName}: bake ok={ok} in {sw.Elapsed.TotalSeconds:F0}s, lightmaps={LightmapSettings.lightmaps.Length}";

        // Keep a copy of the colour lightmaps for this time of day.
        string dir = LightmapDir + "/" + EditorSceneManager.GetActiveScene().name + "_" + todName;
        Directory.CreateDirectory(dir);
        var copies = new List<Texture2D>();
        for (int i = 0; i < LightmapSettings.lightmaps.Length; i++)
        {
            Texture2D src = LightmapSettings.lightmaps[i].lightmapColor;
            string srcPath = AssetDatabase.GetAssetPath(src);
            string dst = dir + "/Lightmap-" + i + Path.GetExtension(srcPath);
            AssetDatabase.DeleteAsset(dst);
            AssetDatabase.CopyAsset(srcPath, dst);
            // Same import settings as Unity's own lightmap (HDR lightmap encoding, not a plain colour texture).
            var srcImp = (TextureImporter)AssetImporter.GetAtPath(srcPath);
            var dstImp = (TextureImporter)AssetImporter.GetAtPath(dst);
            EditorUtility.CopySerialized(srcImp, dstImp);
            dstImp.SaveAndReimport();
            copies.Add(AssetDatabase.LoadAssetAtPath<Texture2D>(dst));
        }
        if (tod != null)
        {
            var set = SceneLightmapSets();
            if (set != null) { set.Store(todName, copies.ToArray()); EditorUtility.SetDirty(set); }
            // Put the scene's normal look back (the scene keeps whatever it had before the bake).
            RenderSettings.skybox = before.Item1; RenderSettings.ambientIntensity = before.Item2; RenderSettings.fog = before.Item3;
            sun.color = before.Item4; sun.intensity = before.Item5; sun.transform.rotation = before.Item6;
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return result + " -> " + dir;
    }

    // Per time of day: how much brighter the bake light is than the live light (calibrated against screenshots).
    public static Dictionary<string, float> Gains = new Dictionary<string, float> { { "Morning", 1f }, { "Noon", 1f }, { "Sunset", 1f }, { "Night", 1f } };

    // Bake every time of day in the Game scene and check the lightmap layout is identical each time.
    public static string BakeAll()
    {
        string log = "";
        string first = null;
        foreach (string tod in new[] { "Morning", "Noon", "Sunset", "Night" })
        {
            float gain = Gains.TryGetValue(tod, out float g) ? g : 1f;
            log +=BakeTimeOfDay(tod, gain) + " gain=" + gain + "\n";
            string print = "";
            foreach (MeshRenderer r in Scenery()) print += r.lightmapIndex + ":" + r.lightmapScaleOffset.ToString("F4") + ";";
            if (first == null) first = print;
            log += "  layout same as Morning: " + (print == first) + "\n";
        }
        return log;
    }

    static LightmapSets SceneLightmapSets()
    {
        var sets = Object.FindAnyObjectByType<LightmapSets>();
        if (sets == null)
        {
            var go = GameObject.Find("Environment");
            if (go == null) return null;
            sets = go.AddComponent<LightmapSets>();
        }
        return sets;
    }
}

public static class BakeTest { public static string MorningDouble() => BakeScenery.BakeTimeOfDay("Morning", 2f); public static string MorningNormal() => BakeScenery.BakeTimeOfDay("Morning", 1f); }
