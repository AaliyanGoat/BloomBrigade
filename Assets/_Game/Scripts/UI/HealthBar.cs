using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD bar for one base: the fill is scaled on X from 0 to 1, with "current / max" text.
// The fill slides smoothly to the new value. A white "ghost" bar behind it shows the health
// just lost and drains a moment later. When health is low the fill pulses red.
public class HealthBar : MonoBehaviour
{
    [SerializeField] private BaseHealth health;
    [SerializeField] private RectTransform fill;   // pivot on the left so it shrinks to the left
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private string prefix = "Nest";
    [SerializeField] private float slideSpeed = 4f;     // how fast the fill catches up (per second)
    [SerializeField] private float ghostDelay = 0.4f;   // seconds before the ghost starts draining
    [SerializeField] private float ghostSpeed = 0.8f;   // ghost drain speed (fraction per second)
    [SerializeField] private bool pulseWhenLow = false; // on for the hive bar only
    [SerializeField] private float lowFraction = 0.3f;
    [SerializeField] private Color lowColor = new Color(1f, 0.2f, 0.15f);

    private RectTransform ghost;
    private Image fillImage, ghostImage;
    private Color normalColor;
    private float target = 1f, shown = 1f, ghostShown = 1f, ghostWait;

    // Make the ghost bar: a white copy of the fill, drawn just behind it.
    private void Awake()
    {
        fillImage = fill.GetComponent<Image>();
        if (fillImage != null) normalColor = fillImage.color;
        ghost = Instantiate(fill, fill.parent);
        ghost.name = "Ghost";
        ghost.SetSiblingIndex(fill.GetSiblingIndex());   // same parent, one step behind the fill
        ghostImage = ghost.GetComponent<Image>();
        if (ghostImage != null) ghostImage.color = new Color(1f, 1f, 1f, 0.85f);
    }

    private void OnEnable() { health.OnHealthChanged += Show; }
    private void OnDisable() { health.OnHealthChanged -= Show; }

    // Show a 0-1 amount on a bar fill. A rounded (Sliced) fill changes its width so the round ends keep
    // their shape (hidden when too short to draw); a plain fill is simply scaled on X.
    public static void SetAmount(RectTransform bar, Image image, float amount)
    {
        amount = Mathf.Clamp01(amount);
        if (image == null || image.type != Image.Type.Sliced) { bar.localScale = new Vector3(amount, 1f, 1f); return; }
        bar.localScale = Vector3.one;
        bar.anchorMax = new Vector2(amount, bar.anchorMax.y);
        image.enabled = bar.rect.width > 4f;
    }

    // New value. Going up (a new run) snaps at once; going down slides.
    private void Show(int current, int max)
    {
        target = max > 0 ? (float)current / max : 0f;
        if (target >= shown) { shown = target; ghostShown = target; }
        else ghostWait = ghostDelay;
        valueText.text = prefix + "  " + current + " / " + max;
    }

    // Unscaled time, so the bars still move during the slow-motion finish.
    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        shown = Mathf.MoveTowards(shown, target, Mathf.Max(0.02f, Mathf.Abs(shown - target)) * slideSpeed * dt);
        if (ghostWait > 0f) ghostWait -= dt;
        else ghostShown = Mathf.MoveTowards(ghostShown, shown, ghostSpeed * dt);

        SetAmount(fill, fillImage, shown);
        SetAmount(ghost, ghostImage, Mathf.Max(ghostShown, shown));

        if (fillImage == null) return;
        if (pulseWhenLow && target > 0f && target <= lowFraction)
            fillImage.color = Color.Lerp(normalColor, lowColor, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
        else
            fillImage.color = normalColor;
    }
}
