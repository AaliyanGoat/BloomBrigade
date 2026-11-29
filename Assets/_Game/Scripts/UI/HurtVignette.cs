using UnityEngine;
using UnityEngine.UI;

// Red edges on the screen: a quick flash every time wasps hit the hive, and a slow heartbeat pulse
// while the hive is low on health, so the player feels the danger without reading the bar.
// The vignette picture (clear in the middle, red at the edges) is made in code.
[RequireComponent(typeof(Image))]
public class HurtVignette : MonoBehaviour
{
    [SerializeField] private BaseHealth hive;
    [SerializeField] private float flashAlpha = 0.55f;
    [SerializeField] private float flashFade = 2.5f;      // alpha lost per second
    [SerializeField] private float lowHealth = 0.3f;      // heartbeat below 30% health
    [SerializeField] private float heartbeatAlpha = 0.35f;
    [SerializeField] private float heartbeatRate = 1.6f;  // beats per second

    private Image image;
    private float flash;
    private bool low;

    private void Awake()
    {
        image = GetComponent<Image>();
        image.raycastTarget = false;
        image.sprite = MakeVignette();
        image.color = new Color(1f, 0.1f, 0.05f, 0f);
    }

    private void OnEnable() { hive.OnDamaged += HandleDamaged; hive.OnHealthChanged += HandleHealth; }
    private void OnDisable() { hive.OnDamaged -= HandleDamaged; hive.OnHealthChanged -= HandleHealth; }

    private void HandleDamaged() => flash = flashAlpha;
    private void HandleHealth(int current, int max) => low = max > 0 && current > 0 && (float)current / max <= lowHealth;

    private void Update()
    {
        var game = GameManager.Instance;
        bool playing = game != null && game.State == GameState.Playing;
        flash = Mathf.MoveTowards(flash, 0f, flashFade * Time.unscaledDeltaTime);
        float beat = 0f;
        if (low && playing)
        {
            // Two quick thumps per beat, like a heart.
            float p = Mathf.Repeat(Time.unscaledTime * heartbeatRate, 1f);
            beat = heartbeatAlpha * Mathf.Max(Bump(p, 0.08f), 0.7f * Bump(p, 0.3f));
        }
        Color c = image.color; c.a = Mathf.Max(flash, beat); image.color = c;
    }

    private static float Bump(float x, float centre) => Mathf.Clamp01(1f - Mathf.Abs(x - centre) / 0.1f);

    // 128 x 128: transparent centre, fading to full alpha at the edges.
    private static Sprite MakeVignette()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) * 0.6f + Mathf.Sqrt(dx * dx + dy * dy) * 0.4f;
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.05f, d));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}
