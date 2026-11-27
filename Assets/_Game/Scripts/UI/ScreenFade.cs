using UnityEngine;

// A menu screen fades in and slides up a little every time it is shown.
[RequireComponent(typeof(CanvasGroup))]
public class ScreenFade : MonoBehaviour
{
    [SerializeField] private float duration = 0.25f;
    [SerializeField] private float slideDistance = 60f;   // pixels below its place it starts from

    private CanvasGroup group;
    private RectTransform rect;
    private Vector2 home;
    private float t;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
    }

    // Start the animation from the beginning each time the screen opens.
    private void OnEnable()
    {
        t = 0f;
        Apply(0f);
    }

    private void Update()
    {
        if (t >= duration) return;
        t += Time.unscaledDeltaTime;
        Apply(Mathf.Clamp01(t / duration));
    }

    // 0 = invisible and lower down, 1 = fully visible in place (eased).
    private void Apply(float p)
    {
        float eased = 1f - (1f - p) * (1f - p);
        group.alpha = eased;
        rect.anchoredPosition = home + Vector2.down * slideDistance * (1f - eased);
    }
}
