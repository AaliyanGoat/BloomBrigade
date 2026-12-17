using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Low and Lowest graphics tiers: "render once, draw copies" for the swarm.
// When a level starts, the bee is rendered ONCE per look (normal with the player's skin, Armored,
// Bomber, Royal) in two wing positions, from the game camera's angle and lit by the level's sun,
// into a small picture sheet (with its outline baked in). Every frame the whole swarm is then drawn
// as ONE mesh of flat copies of those pictures, each turned to its bee's heading and sized like it,
// with the wings flapping between the two pictures. At the bees' size on screen (~20 pixels) it looks
// like the 3D bee; 500 bees cost one draw instead of thousands of draws and millions of triangles.
// Medium and High keep the full 3D bees.
public class BeeImpostors : MonoBehaviour
{
    private const int Looks = 4, Frames = 2, Cell = 128, BakeLayer = 31;

    private BeeSpawner spawner;
    private Bee prefab;
    private RenderTexture sheet;
    private Material material;
    private Mesh mesh;
    private readonly List<Vector3> verts = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<int> tris = new List<int>();
    private float halfSize;      // world half-size of a normal bee's picture
    private Vector3 centreOffset; // from the bee's position to its picture centre (local, normal size)
    private Quaternion bakedCamRotation;
    private bool active;

    public static bool TierWantsImpostors => GraphicsManager.Tier <= GraphicsTier.Low;

    public void Init(BeeSpawner owner, Bee beePrefab) { spawner = owner; prefab = beePrefab; }

    private void LateUpdate()
    {
        bool want = TierWantsImpostors && spawner != null;
        IReadOnlyList<Bee> bees = spawner != null ? spawner.ActiveBees : null;
        if (want != active)
        {
            active = want;
            if (bees != null) foreach (Bee b in bees) b.SetDrawnByInstancer(active);
        }
        if (!active || bees == null) return;
        Camera cam = Camera.main;
        if (cam == null) return;
        if (sheet == null || Quaternion.Angle(bakedCamRotation, cam.transform.rotation) > 5f) Bake(cam);

        verts.Clear(); uvs.Clear(); tris.Clear();
        Vector3 right = cam.transform.right, up = cam.transform.up;
        // The bee's "forward" (+Z) as seen on screen, to turn each picture to its bee's heading.
        float baseAngle = Mathf.Atan2(Vector3.Dot(Vector3.forward, up), Vector3.Dot(Vector3.forward, right));
        float time = Time.time;
        for (int i = 0; i < bees.Count; i++)
        {
            Bee bee = bees[i];
            if (bee.IsDead) continue;
            bee.SetDrawnByInstancer(true);
            float s = bee.SizeScale;
            Vector3 fwd = bee.transform.forward;
            float angle = Mathf.Atan2(Vector3.Dot(fwd, up), Vector3.Dot(fwd, right)) - baseAngle;
            float c = Mathf.Cos(angle) * halfSize * s, sn = Mathf.Sin(angle) * halfSize * s;
            Vector3 r = right * c + up * sn, u = -right * sn + up * c;
            Vector3 centre = bee.transform.position + bee.transform.rotation * (centreOffset * s);

            WingFlap w = bee.Wings;
            int frame = w != null && Mathf.Sin(time * w.FlapSpeed + w.Phase) < 0f ? 1 : 0;
            int look = bee.LookIndex;
            float u0 = (float)look / Looks, u1 = (float)(look + 1) / Looks;
            float v0 = (float)frame / Frames, v1 = (float)(frame + 1) / Frames;

            int v = verts.Count;
            verts.Add(centre - r - u); uvs.Add(new Vector2(u0, v0));
            verts.Add(centre + r - u); uvs.Add(new Vector2(u1, v0));
            verts.Add(centre + r + u); uvs.Add(new Vector2(u1, v1));
            verts.Add(centre - r + u); uvs.Add(new Vector2(u0, v1));
            tris.Add(v); tris.Add(v + 2); tris.Add(v + 1);
            tris.Add(v); tris.Add(v + 3); tris.Add(v + 2);
        }
        if (verts.Count == 0) return;
        if (mesh == null) { mesh = new Mesh { name = "BeeCopies" }; mesh.MarkDynamic(); mesh.indexFormat = IndexFormat.UInt32; }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0, false);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 100000f);
        var rp = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = 0 };
        Graphics.RenderMesh(rp, mesh, 0, Matrix4x4.identity);
    }

    // ---------- render the bee once per look and wing position ----------
    private void Bake(Camera gameCam)
    {
        bakedCamRotation = gameCam.transform.rotation;
        if (sheet == null) sheet = new RenderTexture(Cell * Looks, Cell * Frames, 16, RenderTextureFormat.ARGB32) { name = "BeeCopySheet", filterMode = FilterMode.Bilinear };
        if (material == null)
        {
            var template = Resources.Load<Material>("BeeImpostor");
            material = new Material(template) { name = "BeeCopies" };
        }
        material.SetTexture("_BaseMap", sheet);

        var holder = new GameObject("BeeCopyHolder");
        holder.SetActive(false);
        Bee copy = Instantiate(prefab, holder.transform);
        GameObject go = copy.gameObject;
        go.transform.SetPositionAndRotation(new Vector3(0f, -600f, 0f), Quaternion.identity);
        WingFlap wings = go.GetComponent<WingFlap>();
        Transform left = wings != null ? wings.LeftWing : null, rightWing = wings != null ? wings.RightWing : null;
        Vector3 axis = wings != null ? wings.FlapAxis : Vector3.right;
        float flap = wings != null ? wings.FlapAngle : 35f;
        Quaternion leftRest = left != null ? left.localRotation : Quaternion.identity, rightRest = rightWing != null ? rightWing.localRotation : Quaternion.identity;
        foreach (MonoBehaviour mb in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
        foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        foreach (TrailRenderer t in go.GetComponentsInChildren<TrailRenderer>(true)) t.enabled = false;
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BakeLayer;
        var parts = go.GetComponentsInChildren<MeshRenderer>(true);
        var originals = new Material[parts.Length][];
        for (int i = 0; i < parts.Length; i++) { originals[i] = parts[i].sharedMaterials; parts[i].shadowCastingMode = ShadowCastingMode.Off; parts[i].forceRenderingOff = false; }
        go.transform.SetParent(null, true);
        go.SetActive(true);
        Destroy(holder);

        Bounds b = new Bounds(go.transform.position, Vector3.zero); bool first = true;
        foreach (MeshRenderer r in parts) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
        float radius = b.extents.magnitude * 1.05f;
        halfSize = radius;
        centreOffset = b.center - go.transform.position;

        var camGo = new GameObject("BeeCopyCamera");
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
        var cell = new RenderTexture(Cell, Cell, 16, RenderTextureFormat.ARGB32);
        cam.targetTexture = cell;

        SkinData skin = Skins.CurrentBee;
        bool skinned = skin != null && !skin.isDefault;
        Color[] tints = { Color.white, SpecialBees.ArmoredColor, SpecialBees.BomberColor, QueenBee.RoyalBeeTint };
        for (int look = 0; look < Looks; look++)
        {
            for (int i = 0; i < parts.Length; i++)
            {
                bool skinPart = parts[i].name == "Body" || parts[i].name == "Head";
                var mats = new Material[originals[i].Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = Bee.Variant(originals[i][m], look, tints[look], skinned && skinPart ? skin : null);
                parts[i].sharedMaterials = mats;
            }
            for (int frame = 0; frame < Frames; frame++)
            {
                float angle = frame == 0 ? flap : -flap;
                if (left != null) left.localRotation = leftRest * Quaternion.AngleAxis(angle, axis);
                if (rightWing != null) rightWing.localRotation = rightRest * Quaternion.AngleAxis(-angle, axis);
                cam.Render();
                Graphics.CopyTexture(cell, 0, 0, 0, 0, Cell, Cell, sheet, 0, 0, look * Cell, frame * Cell);
            }
        }
        cam.targetTexture = null;
        cell.Release();
        Destroy(camGo);
        Destroy(go);
    }

    private void OnDestroy()
    {
        if (sheet != null) sheet.Release();
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
    }
}
