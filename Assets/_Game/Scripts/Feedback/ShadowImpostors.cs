using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// "Render once, draw copies" shadows for the swarm (the technique swarm games like Mob Control use).
// Real-time shadows cost a separate shadow draw for every part of every bee in every shadow cascade:
// with hundreds of bees that alone dropped a phone to 2 FPS. Instead, each kind of unit (bee, each
// wasp type, the Queen) is rendered ONCE from the sun's exact direction into a small texture: that is
// its real shadow shape. Every frame, one mesh with a copy of that shadow under every unit is drawn:
// projected along the sun direction onto the ground, so it has the right length, direction and shape,
// and it turns with the unit. One draw call per kind of unit, however many there are.
// The units themselves stop casting real-time shadows (everything else still does).
public class ShadowImpostors : MonoBehaviour
{
    [SerializeField] private Material shadowMaterial;   // transparent, black, alpha from the texture
    [SerializeField] private BeeSpawner bees;
    [SerializeField] private WaspSpawner wasps;
    [SerializeField] private QueenBee queen;
    [SerializeField] private float groundY = 0.01f;     // just above the lane
    [SerializeField] private int textureSize = 128;
    [SerializeField] private float darkness = 0.55f;     // how dark a shadow is (matched to the real-time shadows)

    private const int BakeLayer = 31;

    private class Kind
    {
        public RenderTexture texture;
        public Material material;
        public Vector3 halfRight, halfUp;   // shadow quad half-axes on the ground (for scale 1, no turn)
        public Vector3 offset;              // from the unit's position to the shadow's centre
        public float refScale;
        public readonly Mesh mesh = new Mesh();
        public readonly List<Vector3> verts = new List<Vector3>();
        public readonly List<Vector2> uvs = new List<Vector2>();
        public readonly List<int> tris = new List<int>();
    }

    private readonly Dictionary<GameObject, Kind> kinds = new Dictionary<GameObject, Kind>();
    private Kind beeKind, queenKind;
    private Vector3 sunDir;

    private void UpdateSun()
    {
        Light sun = RenderSettings.sun;
        sunDir = sun != null ? sun.transform.forward : new Vector3(0.3f, -0.8f, 0.5f).normalized;
        if (sunDir.y > -0.05f) sunDir.y = -0.05f;
        sunDir.Normalize();
    }

    private void LateUpdate()
    {
        if (shadowMaterial == null) return;
        UpdateSun();   // the level's time of day sets the sun in GameManager.Start
        foreach (Kind k in kinds.Values) Begin(k);
        if (beeKind != null) Begin(beeKind);
        if (queenKind != null) Begin(queenKind);

        if (bees != null)
        {
            IReadOnlyList<Bee> list = bees.ActiveBees;
            for (int i = 0; i < list.Count; i++)
            {
                Bee b = list[i];
                if (beeKind == null) beeKind = Make(b.gameObject);
                Add(beeKind, b.transform);
            }
        }
        if (wasps != null)
        {
            IReadOnlyList<Wasp> list = wasps.ActiveWasps;
            for (int i = 0; i < list.Count; i++)
            {
                Wasp w = list[i];
                if (w == null || !w.gameObject.activeInHierarchy) continue;
                GameObject key = w.Data != null && w.Data.prefab != null ? w.Data.prefab.gameObject : null;
                if (key == null) continue;
                if (!kinds.TryGetValue(key, out Kind k)) kinds[key] = k = Make(w.gameObject);
                Add(k, w.transform);
            }
        }
        if (queen != null && queen.IsFlying)
        {
            if (queenKind == null) queenKind = Make(queen.gameObject);
            Add(queenKind, queen.transform);
        }

        foreach (Kind k in kinds.Values) Draw(k);
        if (beeKind != null) Draw(beeKind);
        if (queenKind != null) Draw(queenKind);
    }

    // ---------- render a unit's shadow shape once ----------
    private Kind Make(GameObject source)
    {
        // A copy made under an inactive holder (so none of its scripts wake up), stripped down to the
        // parts that really cast a shadow, then shown at a far-away spot, facing +Z, on a private layer.
        var holder = new GameObject("ShadowShapeHolder");
        holder.SetActive(false);
        GameObject copy = Instantiate(source, holder.transform);
        copy.transform.SetPositionAndRotation(new Vector3(0f, -500f, 0f), Quaternion.identity);
        copy.transform.localScale = source.transform.lossyScale;
        foreach (MonoBehaviour mb in copy.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (Collider c in copy.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (Rigidbody rb in copy.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        foreach (Transform t in copy.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BakeLayer;
        Renderer[] sourceParts = source.GetComponentsInChildren<Renderer>(true);
        Bee sourceBee = source.GetComponent<Bee>();
        Renderer[] copyParts = copy.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < copyParts.Length; i++)
        {
            Renderer r = copyParts[i];
            bool shown = i < sourceParts.Length && (sourceParts[i].enabled || (sourceBee != null && System.Array.IndexOf(sourceBee.DrawParts, sourceParts[i]) >= 0));   // picture-copy bees switch their parts off
            bool casts = shown && sourceParts[i].gameObject.activeInHierarchy
                         && sourceParts[i].shadowCastingMode != ShadowCastingMode.Off && r is MeshRenderer;
            if (casts)
            {
                // Only materials with a shadow pass cast a real shadow (not the outline or text).
                var keep = new List<Material>();
                foreach (Material m in r.sharedMaterials) if (m != null && HasShadowPass(m)) keep.Add(m);
                casts = keep.Count > 0;
                if (casts) r.sharedMaterials = keep.ToArray();
            }
            r.enabled = casts;
            r.forceRenderingOff = false;   // wasps drawn as picture copies have this on
        }
        copy.transform.SetParent(null, true);
        Destroy(holder);

        Bounds bounds = new Bounds(copy.transform.position, Vector3.one * 0.1f);
        bool first = true;
        foreach (Renderer r in copy.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (first) { bounds = r.bounds; first = false; } else bounds.Encapsulate(r.bounds);
        }

        // An orthographic camera looking exactly along the sunlight.
        var camGo = new GameObject("ShadowShapeCamera");
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        float radius = bounds.extents.magnitude;
        cam.orthographicSize = radius;
        cam.aspect = 1f;
        cam.nearClipPlane = 0.01f;
        cam.farClipPlane = radius * 4f + 1f;
        cam.cullingMask = 1 << BakeLayer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        cam.allowHDR = false;
        cam.allowMSAA = false;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.renderShadows = false;
        Vector3 camUp = Vector3.Cross(sunDir, Vector3.right).sqrMagnitude > 0.01f ? Vector3.ProjectOnPlane(Vector3.forward, sunDir).normalized : Vector3.up;
        cam.transform.SetPositionAndRotation(bounds.center - sunDir * (radius * 2f), Quaternion.LookRotation(sunDir, camUp));

        var kind = new Kind { refScale = copy.transform.lossyScale.x };
        kind.texture = new RenderTexture(textureSize, textureSize, 16, RenderTextureFormat.ARGB32) { name = "ShadowShape_" + source.name, filterMode = FilterMode.Bilinear };
        cam.targetTexture = kind.texture;
        cam.Render();
        cam.targetTexture = null;
        Destroy(camGo);
        Destroy(copy);

        // Where the picture lands on the ground: each image axis projected along the sun onto the plane.
        Vector3 right = cam.transform.right * radius, up = cam.transform.up * radius;
        kind.halfRight = right - sunDir * (right.y / sunDir.y);
        kind.halfUp = up - sunDir * (up.y / sunDir.y);
        // The shadow centre is the unit centre slid along the sunlight down to the ground (done per frame).
        kind.offset = bounds.center - copy.transform.position;

        kind.material = new Material(shadowMaterial) { name = "ShadowCopies_" + source.name };
        kind.material.SetTexture("_BaseMap", kind.texture);
        Color col = kind.material.GetColor("_BaseColor"); col.a = darkness; kind.material.SetColor("_BaseColor", col);
        kind.mesh.MarkDynamic();
        return kind;
    }

    private static bool HasShadowPass(Material m)
    {
        for (int p = 0; p < m.passCount; p++) if (m.GetPassName(p) == "ShadowCaster") return true;
        return false;
    }

    // ---------- one mesh of shadow copies per kind ----------
    private static void Begin(Kind k) { k.verts.Clear(); k.uvs.Clear(); k.tris.Clear(); }

    private readonly HashSet<Transform> switchedOff = new HashSet<Transform>();

    private void Add(Kind k, Transform unit)
    {
        // The first time a unit gets its copied shadow, its own real-time shadow is switched off.
        if (switchedOff.Add(unit))
            foreach (Renderer part in unit.GetComponentsInChildren<Renderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
        float s = unit.lossyScale.x / Mathf.Max(0.0001f, k.refScale);
        Vector3 centre = unit.position + unit.rotation * (k.offset * s);
        Vector3 ground = centre - sunDir * ((centre.y - groundY) / sunDir.y);
        // Turn the shadow with the unit (around the vertical axis).
        Quaternion turn = Quaternion.Euler(0f, unit.eulerAngles.y, 0f);
        Vector3 r = turn * k.halfRight * s, u = turn * k.halfUp * s;
        r.y = 0f; u.y = 0f;
        int v = k.verts.Count;
        k.verts.Add(ground - r - u); k.uvs.Add(new Vector2(0f, 0f));
        k.verts.Add(ground + r - u); k.uvs.Add(new Vector2(1f, 0f));
        k.verts.Add(ground + r + u); k.uvs.Add(new Vector2(1f, 1f));
        k.verts.Add(ground - r + u); k.uvs.Add(new Vector2(0f, 1f));
        k.tris.Add(v); k.tris.Add(v + 2); k.tris.Add(v + 1);
        k.tris.Add(v); k.tris.Add(v + 3); k.tris.Add(v + 2);
    }

    private static void Draw(Kind k)
    {
        if (k.verts.Count == 0) return;
        k.mesh.Clear();
        k.mesh.SetVertices(k.verts);
        k.mesh.SetUVs(0, k.uvs);
        k.mesh.SetTriangles(k.tris, 0, true);
        var rp = new RenderParams(k.material)
        {
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            layer = 0,
            worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f)
        };
        Graphics.RenderMesh(rp, k.mesh, 0, Matrix4x4.identity);
    }

    private void OnDestroy()
    {
        foreach (Kind k in kinds.Values) Release(k);
        if (beeKind != null) Release(beeKind);
        if (queenKind != null) Release(queenKind);
    }

    private static void Release(Kind k)
    {
        if (k.texture != null) k.texture.Release();
        Destroy(k.mesh);
        Destroy(k.material);
    }
}
