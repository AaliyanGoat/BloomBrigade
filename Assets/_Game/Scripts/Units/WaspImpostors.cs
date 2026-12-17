using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Low and Lowest graphics tiers: wasps drawn as picture copies, like the bees (see BeeImpostors).
// Each wasp type is rendered ONCE from the game camera's angle (outline included on Low) into a
// picture; every frame all wasps of that type are one mesh of copies, turned to their heading.
// A dying wasp (white flash, flung up) and the Wasp Empress boss are always drawn as real 3D models.
public class WaspImpostors : MonoBehaviour
{
    private const int Cell = 128, BakeLayer = 31;

    private class Kind
    {
        public RenderTexture picture;
        public Material material;
        public float halfSize, refScale;
        public Vector3 centreOffset;
        public Mesh mesh;
        public readonly List<Vector3> verts = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<int> tris = new List<int>();
    }

    private WaspSpawner spawner;
    private readonly Dictionary<Object, Kind> kinds = new Dictionary<Object, Kind>();
    private Quaternion bakedCamRotation;

    public void Init(WaspSpawner owner) => spawner = owner;

    private void LateUpdate()
    {
        if (spawner == null) return;
        bool want = BeeImpostors.TierWantsImpostors;
        IReadOnlyList<Wasp> wasps = spawner.ActiveWasps;
        Camera cam = Camera.main;
        if (cam == null) return;
        if (want && Quaternion.Angle(bakedCamRotation, cam.transform.rotation) > 5f) { Clear(); bakedCamRotation = cam.transform.rotation; }

        foreach (Kind k in kinds.Values) { k.verts.Clear(); k.uvs.Clear(); k.tris.Clear(); }
        Vector3 right = cam.transform.right, up = cam.transform.up;
        float baseAngle = Mathf.Atan2(Vector3.Dot(Vector3.forward, up), Vector3.Dot(Vector3.forward, right));
        for (int i = 0; i < wasps.Count; i++)
        {
            Wasp w = wasps[i];
            if (w == null) continue;
            Object key = w.Data;
            bool copy = want && key != null && !w.IsDead && !w.IsBoss;
            w.SetDrawnAsCopy(copy);
            if (!copy) continue;
            if (!kinds.TryGetValue(key, out Kind k)) kinds[key] = k = Bake(w.gameObject, cam);

            float s = w.transform.lossyScale.x / Mathf.Max(0.0001f, k.refScale);
            Vector3 fwd = w.transform.forward;
            float angle = Mathf.Atan2(Vector3.Dot(fwd, up), Vector3.Dot(fwd, right)) - baseAngle;
            float c = Mathf.Cos(angle) * k.halfSize * s, sn = Mathf.Sin(angle) * k.halfSize * s;
            Vector3 r = right * c + up * sn, u = -right * sn + up * c;
            Vector3 centre = w.transform.position + w.transform.rotation * (k.centreOffset * s);
            int v = k.verts.Count;
            k.verts.Add(centre - r - u); k.uvs.Add(new Vector2(0f, 0f));
            k.verts.Add(centre + r - u); k.uvs.Add(new Vector2(1f, 0f));
            k.verts.Add(centre + r + u); k.uvs.Add(new Vector2(1f, 1f));
            k.verts.Add(centre - r + u); k.uvs.Add(new Vector2(0f, 1f));
            k.tris.Add(v); k.tris.Add(v + 2); k.tris.Add(v + 1);
            k.tris.Add(v); k.tris.Add(v + 3); k.tris.Add(v + 2);
        }

        foreach (Kind k in kinds.Values)
        {
            if (k.verts.Count == 0) continue;
            if (k.mesh == null) { k.mesh = new Mesh { name = "WaspCopies" }; k.mesh.MarkDynamic(); }
            k.mesh.Clear();
            k.mesh.SetVertices(k.verts);
            k.mesh.SetUVs(0, k.uvs);
            k.mesh.SetTriangles(k.tris, 0, false);
            k.mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
            Graphics.RenderMesh(new RenderParams(k.material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, k.mesh, 0, Matrix4x4.identity);
        }
    }

    // Render one wasp type once, from the game camera's angle, lit by the level's sun.
    private Kind Bake(GameObject prefab, Camera gameCam)
    {
        var holder = new GameObject("WaspCopyHolder");
        holder.SetActive(false);
        GameObject go = Instantiate(prefab, holder.transform);
        go.transform.SetPositionAndRotation(new Vector3(0f, -650f, 0f), Quaternion.identity);
        foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BakeLayer;
        var parts = new List<Renderer>();
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            bool body = r is MeshRenderer && r.GetComponent<TMPro.TextMeshPro>() == null && r.gameObject.activeSelf;
            r.enabled = body;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.forceRenderingOff = false;
            if (body) parts.Add(r);
        }
        go.transform.SetParent(null, true);
        go.SetActive(true);
        Destroy(holder);

        Bounds b = new Bounds(go.transform.position, Vector3.one * 0.1f); bool first = true;
        foreach (Renderer r in parts) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        float radius = b.extents.magnitude * 1.05f;
        var kind = new Kind { halfSize = radius, refScale = go.transform.lossyScale.x, centreOffset = b.center - go.transform.position };

        var camGo = new GameObject("WaspCopyCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = radius; cam.aspect = 1f;
        cam.nearClipPlane = 0.01f; cam.farClipPlane = radius * 6f;
        cam.cullingMask = 1 << BakeLayer;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.allowHDR = false; cam.allowMSAA = false;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false; data.renderShadows = false;
        cam.transform.rotation = gameCam.transform.rotation;
        cam.transform.position = b.center - cam.transform.forward * radius * 3f;
        kind.picture = new RenderTexture(Cell, Cell, 16, RenderTextureFormat.ARGB32) { name = "WaspCopy_" + prefab.name, filterMode = FilterMode.Bilinear };
        cam.targetTexture = kind.picture;
        cam.Render();
        cam.targetTexture = null;
        Destroy(camGo);
        Destroy(go);

        kind.material = new Material(Resources.Load<Material>("BeeImpostor")) { name = "WaspCopies_" + prefab.name };
        kind.material.SetTexture("_BaseMap", kind.picture);
        return kind;
    }

    private void Clear()
    {
        foreach (Kind k in kinds.Values) { if (k.picture != null) k.picture.Release(); if (k.mesh != null) Destroy(k.mesh); if (k.material != null) Destroy(k.material); }
        kinds.Clear();
    }

    private void OnDestroy() => Clear();
}
