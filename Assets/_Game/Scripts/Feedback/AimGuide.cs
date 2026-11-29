using UnityEngine;

// A soft dotted line on the ground from the hive up the lane, showing where the bees will fly.
// It fades out towards the far end, scrolls forward while firing, and hides when not playing.
// The dots are a small texture made in code, so no extra art file is needed.
[RequireComponent(typeof(LineRenderer))]
public class AimGuide : MonoBehaviour
{
    [SerializeField] private Transform muzzle;        // the line starts here and follows the cannon
    [SerializeField] private float length = 14f;      // how far up the lane it reaches
    [SerializeField] private float height = 0.06f;    // just above the ground
    [SerializeField] private float width = 0.28f;
    [SerializeField] private float dotsPerUnit = 1.3f;
    [SerializeField] private float scrollSpeed = 2.5f; // dots move forward while firing
    [SerializeField] private Color color = new Color(1f, 0.97f, 0.75f, 0.9f);

    private LineRenderer line;
    private Material material;
    private float offset;

    // Build the line and its dotted texture once.
    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.widthMultiplier = width;
        line.textureMode = LineTextureMode.Tile;
        line.alignment = LineAlignment.TransformZ;   // lies flat: the object is rotated to face up
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;

        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        material.SetFloat("_Surface", 1f);   // transparent
        material.SetFloat("_Blend", 0f);     // alpha blend
        material.SetOverrideTag("RenderType", "Transparent");
        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        material.SetInt("_ZWrite", 0);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.renderQueue = 3000;
        material.mainTexture = MakeDotTexture();
        material.mainTextureScale = new Vector2(dotsPerUnit, 1f);   // Tile mode repeats once per world unit
        line.material = material;

        // Fade along the length: strong near the hive, gone at the far end.
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(color.a, 0f), new GradientAlphaKey(color.a * 0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
        line.colorGradient = gradient;
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    // One round dot with soft edges and empty space around it; tiling repeats it along the line.
    private static Texture2D MakeDotTexture()
    {
        const int w = 32, h = 32;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x + 0.5f - w * 0.3f) / (w * 0.22f);   // dot sits in the first part of the tile
                float dy = (y + 0.5f - h * 0.5f) / (h * 0.45f);
                float a = Mathf.Clamp01(1.2f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return tex;
    }

    // Follow the cannon; show only while the level is waiting or being played.
    private void LateUpdate()
    {
        var game = GameManager.Instance;
        bool show = game != null && (game.State == GameState.Playing || game.State == GameState.Ready);
        line.enabled = show;
        if (!show) return;

        Vector3 start = muzzle.position; start.y = height;
        Vector3 end = start + Vector3.forward * length;
        line.SetPosition(0, start);
        line.SetPosition(1, end);

        bool firing = game.State == GameState.Playing && (PointerInput.IsHeld || KeyboardInput.FireHeld);
        if (firing) offset -= scrollSpeed * dotsPerUnit * Time.deltaTime;
        material.mainTextureOffset = new Vector2(offset, 0f);
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
