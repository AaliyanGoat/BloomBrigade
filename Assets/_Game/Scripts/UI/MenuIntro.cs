using UnityEngine;

// Entrance animation for the main menu: every time it opens, each element slides up from below
// and fades in, one after another, with a small springy overshoot. It only moves the elements'
// anchored position and alpha, so UIButtonFX (scale) and TitleFloat still work on top.
public class MenuIntro : MonoBehaviour
{
    [SerializeField] private RectTransform[] elements;   // in the order they should appear
    [SerializeField] private float slide = 220f;         // pixels below their place they start
    [SerializeField] private float stagger = 0.07f;      // seconds between two elements
    [SerializeField] private float duration = 0.45f;

    private Vector2[] homes;
    private CanvasGroup[] groups;
    private float t;

    private void Awake()
    {
        homes = new Vector2[elements.Length];
        groups = new CanvasGroup[elements.Length];
        for (int i = 0; i < elements.Length; i++)
        {
            homes[i] = elements[i].anchoredPosition;
            groups[i] = elements[i].GetComponent<CanvasGroup>();
            if (groups[i] == null) groups[i] = elements[i].gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable() { t = 0f; Apply(); }

    private void Update()
    {
        if (t > duration + stagger * elements.Length) return;
        t += Time.unscaledDeltaTime;
        Apply();
    }

    private void Apply()
    {
        for (int i = 0; i < elements.Length; i++)
        {
            float p = Mathf.Clamp01((t - i * stagger) / duration);
            elements[i].anchoredPosition = homes[i] + Vector2.down * (slide * (1f - EaseOutBack(p)));
            groups[i].alpha = Mathf.Clamp01(p * 2.5f);
        }
    }

    private static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float p = x - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }
}
