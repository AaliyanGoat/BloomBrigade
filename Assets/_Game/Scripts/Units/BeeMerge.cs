using System.Collections.Generic;
using UnityEngine;

// Phones: a bee is 8 small objects (body, head, 2 eye whites, 2 pupils, 2 wings) and 10 draw calls
// (body and head are drawn twice for the outline). The phone measured in testing (Snapdragon 680)
// slows down with the number of objects, not their size: 150 bees = 1,200 objects = 14 FPS.
// This merges, once per bee when it is created:
//   body + head + their outline  -> one object  (sub-meshes: body, head, outline of both)
//   eye whites + pupils          -> one object  (sub-meshes: whites, pupils)
// The wings stay separate so they still flap. Same meshes, same materials, same positions: same look.
// The merged meshes are built once and shared by every bee.
public static class BeeMerge
{
    public static bool ForceOn;   // lets the Editor test the phone path
    public static bool On => ForceOn;   // off: merging throws away the parts' Mesh LOD, and triangles (not draw calls) are what limit phones
    public const string BodyName = "BodyHeadMerged";
    private const string EyesName = "EyesMerged";

    private static Mesh bodyMesh, eyesMesh;
    private static Material[] bodyMats, eyesMats;

    public static void Apply(Bee bee)
    {
        Transform body = Find(bee.transform, "Body");
        Transform head = Find(bee.transform, "Head");
        if (body == null || head == null || body.parent == null) return;
        Transform model = body.parent;
        if (model.Find(BodyName) != null) return;   // already merged

        var eyeWhites = new List<MeshRenderer>();
        var pupils = new List<MeshRenderer>();
        foreach (MeshRenderer r in head.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.transform == head) continue;
            if (r.name.StartsWith("eye")) eyeWhites.Add(r);
            else pupils.Add(r);
        }
        var bodyR = body.GetComponent<MeshRenderer>();
        var headR = head.GetComponent<MeshRenderer>();

        if (bodyMesh == null) Build(model, bodyR, headR, eyeWhites, pupils);

        Make(model, BodyName, bodyMesh, bodyMats, bodyR);
        Make(model, EyesName, eyesMesh, eyesMats, eyeWhites.Count > 0 ? eyeWhites[0] : bodyR);
        bodyR.enabled = false;
        headR.enabled = false;
        foreach (MeshRenderer r in eyeWhites) r.enabled = false;
        foreach (MeshRenderer r in pupils) r.enabled = false;
    }

    private static void Make(Transform model, string name, Mesh mesh, Material[] mats, MeshRenderer like)
    {
        var go = new GameObject(name);
        go.layer = like.gameObject.layer;
        go.transform.SetParent(model, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = like.shadowCastingMode;
        r.receiveShadows = like.receiveShadows;
    }

    // Combine in the Model's local space (parts are at their rest pose when the bee is created).
    private static void Build(Transform model, MeshRenderer bodyR, MeshRenderer headR, List<MeshRenderer> whites, List<MeshRenderer> pupils)
    {
        Matrix4x4 toModel = model.worldToLocalMatrix;
        Mesh body = Combine(new[] { bodyR }, toModel);
        Mesh head = Combine(new[] { headR }, toModel);

        // body, head, then the outline sub-mesh made of both.
        bodyMesh = Stack(new[] { body, head }, outlineOfAll: true);
        bodyMesh.name = "Bee_BodyHead_Merged";
        Material outline = bodyR.sharedMaterials.Length > 1 ? bodyR.sharedMaterials[1] : null;
        bodyMats = outline != null
            ? new[] { bodyR.sharedMaterials[0], headR.sharedMaterials[0], outline }
            : new[] { bodyR.sharedMaterials[0], headR.sharedMaterials[0] };
        if (outline == null) bodyMesh.subMeshCount = 2;

        Mesh w = Combine(whites.ToArray(), toModel);
        Mesh p = Combine(pupils.ToArray(), toModel);
        eyesMesh = Stack(new[] { w, p }, outlineOfAll: false);
        eyesMesh.name = "Bee_Eyes_Merged";
        eyesMats = new[] { whites[0].sharedMaterials[0], pupils[0].sharedMaterials[0] };
    }

    // All renderers into one single-sub-mesh mesh, in Model space.
    private static Mesh Combine(MeshRenderer[] parts, Matrix4x4 toModel)
    {
        var ci = new CombineInstance[parts.Length];
        for (int i = 0; i < parts.Length; i++)
            ci[i] = new CombineInstance { mesh = parts[i].GetComponent<MeshFilter>().sharedMesh, subMeshIndex = 0, transform = toModel * parts[i].transform.localToWorldMatrix };
        var m = new Mesh();
        m.CombineMeshes(ci, true, true);
        return m;
    }

    // Meshes side by side as separate sub-meshes (and optionally one more sub-mesh with all of them).
    private static Mesh Stack(Mesh[] meshes, bool outlineOfAll)
    {
        var verts = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tangents = new List<Vector4>();
        var subs = new List<List<int>>();
        var all = new List<int>();
        foreach (Mesh m in meshes)
        {
            int offset = verts.Count;
            verts.AddRange(m.vertices);
            normals.AddRange(m.normals.Length == m.vertexCount ? m.normals : new Vector3[m.vertexCount]);
            uvs.AddRange(m.uv.Length == m.vertexCount ? m.uv : new Vector2[m.vertexCount]);
            tangents.AddRange(m.tangents.Length == m.vertexCount ? m.tangents : new Vector4[m.vertexCount]);
            var tris = new List<int>();
            foreach (int i in m.triangles) tris.Add(i + offset);
            subs.Add(tris);
            all.AddRange(tris);
        }
        if (outlineOfAll) subs.Add(all);
        var result = new Mesh { indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        result.SetVertices(verts); result.SetNormals(normals); result.SetUVs(0, uvs); result.SetTangents(tangents);
        result.subMeshCount = subs.Count;
        for (int s = 0; s < subs.Count; s++) result.SetTriangles(subs[s], s);
        result.RecalculateBounds();
        return result;
    }

    private static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
        return null;
    }
}
