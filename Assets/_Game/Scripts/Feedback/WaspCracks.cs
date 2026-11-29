using UnityEngine;

// The glowing crack pattern drawn over a wasp just before it shatters.
// One texture and one material are made in code the first time they are needed and shared by
// every wasp, so hundreds of knock-outs cost no extra materials.
public static class WaspCracks
{
    private static Material material;

    public static Material Material
    {
        get
        {
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                material.SetFloat("_Surface", 1f);   // transparent
                material.SetFloat("_Blend", 2f);     // additive: the cracks glow
                material.SetOverrideTag("RenderType", "Transparent");
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3100;
                material.mainTexture = MakeTexture();
            }
            return material;
        }
    }

    // Jagged lines that start near the centre and wander outwards, some splitting in two.
    private static Texture2D MakeTexture()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        var rng = new System.Random(5);
        for (int ray = 0; ray < 9; ray++)
        {
            float angle = ray / 9f * Mathf.PI * 2f + (float)rng.NextDouble() * 0.5f;
            DrawCrack(pixels, size, size / 2f, size / 2f, angle, 26 + rng.Next(18), rng, 2);
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private static void DrawCrack(Color[] px, int size, float x, float y, float angle, int steps, System.Random rng, int splits)
    {
        for (int i = 0; i < steps; i++)
        {
            angle += ((float)rng.NextDouble() - 0.5f) * 0.9f;
            x += Mathf.Cos(angle) * 2f;
            y += Mathf.Sin(angle) * 2f;
            float bright = 1f - i / (float)steps * 0.6f;
            for (int ox = -1; ox <= 1; ox++)
                for (int oy = -1; oy <= 1; oy++)
                {
                    int px0 = Mathf.RoundToInt(x) + ox, py0 = Mathf.RoundToInt(y) + oy;
                    if (px0 < 0 || py0 < 0 || px0 >= size || py0 >= size) continue;
                    float a = (ox == 0 && oy == 0 ? 1f : 0.35f) * bright;
                    int idx = py0 * size + px0;
                    px[idx] = new Color(1f, 0.85f, 0.5f, Mathf.Max(px[idx].a, a));
                }
            if (splits > 0 && i == steps / 2 && rng.NextDouble() < 0.6)
                DrawCrack(px, size, x, y, angle + 0.8f, steps / 2, rng, splits - 1);
        }
    }
}
