using UnityEngine;

// Daytime levels: butterflies flutter over the grass and flowers on both sides of the lane.
// Each one is two flapping wing quads drawn with a wing texture made in code, tinted a pastel colour.
// They wander from point to point and follow the lane when the hive moves up (March, stage 2).
public class Butterflies : MonoBehaviour
{
    [SerializeField] private int count = 14;
    [SerializeField] private float speed = 1.6f;
    [SerializeField] private Color[] colors =
    {
        new Color(1f, 0.85f, 0.3f), new Color(1f, 0.55f, 0.75f), new Color(0.6f, 0.8f, 1f),
        new Color(1f, 1f, 1f), new Color(0.85f, 0.6f, 1f), new Color(1f, 0.6f, 0.3f)
    };

    private Transform[] bodies;
    private Transform[] leftWings, rightWings;
    private Vector3[] targets;
    private float[] phase;
    private bool active;

    public void Setup(bool daytime)
    {
        active = daytime;
        if (!active) { gameObject.SetActive(false); return; }
        var material = MakeMaterial();
        var block = new MaterialPropertyBlock();
        bodies = new Transform[count]; leftWings = new Transform[count]; rightWings = new Transform[count];
        targets = new Vector3[count]; phase = new float[count];
        for (int i = 0; i < count; i++)
        {
            var body = new GameObject("Butterfly").transform;
            body.SetParent(transform, false);
            body.position = RandomSpot(Random.value < 0.5f ? -1f : 1f);
            body.localScale = Vector3.one * Random.Range(0.7f, 0.95f);
            block.SetColor("_BaseColor", colors[Random.Range(0, colors.Length)]);
            leftWings[i] = Wing(body, material, block, -1f);
            rightWings[i] = Wing(body, material, block, 1f);
            bodies[i] = body; targets[i] = RandomSpot(Mathf.Sign(body.position.x)); phase[i] = Random.value * 10f;
        }
    }

    // One wing: a quad hinged at the body (its pivot is moved to the inner edge).
    private static Transform Wing(Transform body, Material material, MaterialPropertyBlock block, float side)
    {
        var hinge = new GameObject(side < 0 ? "LeftWing" : "RightWing").transform;
        hinge.SetParent(body, false);
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(hinge, false);
        quad.transform.localPosition = new Vector3(side * 0.5f, 0f, 0f);
        quad.transform.localRotation = Quaternion.Euler(90f, 0f, side < 0 ? 180f : 0f);   // lying flat, facing up
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = material; r.SetPropertyBlock(block);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return hinge;
    }

    // Somewhere over the grass beside the lane, near the camera's view. Butterflies stay on their own
    // side and only rarely cross over the lane, so they never hide the gates.
    private static Vector3 RandomSpot(float side)
    {
        if (Random.value < 0.08f) side = -side;
        return new Vector3(side * Random.Range(3.8f, 7.5f), Random.Range(0.8f, 2.2f), Random.Range(0f, 38f) + LaneProgress.Offset);
    }

    private void Update()
    {
        if (!active || bodies == null) return;
        float t = Time.time;
        for (int i = 0; i < bodies.Length; i++)
        {
            Transform b = bodies[i];
            Vector3 to = targets[i] - b.position;
            if (to.magnitude < 0.4f || targets[i].z < LaneProgress.Offset - 2f) targets[i] = RandomSpot(Mathf.Sign(b.position.x));
            // Fluttery path: forward to the target plus a little up-and-down bob.
            Vector3 step = to.normalized * speed * Time.deltaTime;
            step.y += Mathf.Sin(t * 5f + phase[i]) * 0.02f;
            b.position += step;
            if (step.sqrMagnitude > 1e-6f) b.rotation = Quaternion.Slerp(b.rotation, Quaternion.LookRotation(new Vector3(to.x, 0f, to.z)), 4f * Time.deltaTime);
            float flap = Mathf.Sin(t * 14f + phase[i]) * 65f;
            leftWings[i].localRotation = Quaternion.Euler(0f, 0f, flap);
            rightWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
    }

    // Transparent, unlit, two-sided material with a rounded wing shape drawn in code.
    private static Material MakeMaterial()
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_Cull", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3000;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size, v = (y + 0.5f) / size * 2f - 1f;    // u: 0 at the body, 1 at the tip
                float upper = Mathf.Clamp01(1f - ((u - 0.55f) * (u - 0.55f) / 0.2f + (v - 0.35f) * (v - 0.35f) / 0.35f));
                float lower = Mathf.Clamp01(1f - ((u - 0.4f) * (u - 0.4f) / 0.12f + (v + 0.4f) * (v + 0.4f) / 0.22f));
                float a = Mathf.Clamp01(Mathf.Max(upper, lower) * 4f);
                float edge = Mathf.Clamp01(1f - Mathf.Max(upper, lower) * 3f);   // darker rim
                tex.SetPixel(x, y, new Color(1f - edge * 0.6f, 1f - edge * 0.6f, 1f - edge * 0.6f, a));
            }
        tex.Apply();
        m.mainTexture = tex;
        return m;
    }
}
