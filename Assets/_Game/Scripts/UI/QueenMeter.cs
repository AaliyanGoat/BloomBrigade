using TMPro;
using UnityEngine;

// HUD meter for the Queen Bee booster. Fills while firing; when full it pulses and says "RELEASE!".
public class QueenMeter : MonoBehaviour
{
    [SerializeField] private QueenLauncher launcher;
    [SerializeField] private RectTransform fill;          // pivot left, scaled 0 → 1 on X
    [SerializeField] private TextMeshProUGUI label;
    [SerializeField] private RectTransform pulseTarget;   // the whole meter
    [SerializeField] private float pulseSpeed = 8f;
    [SerializeField] private float pulseSize = 0.08f;

    private bool ready;

    private void OnEnable() { launcher.OnChargeChanged += Show; }
    private void OnDisable() { launcher.OnChargeChanged -= Show; }

    private void Show(float amount, bool isReady)
    {
        ready = isReady;
        fill.localScale = new Vector3(amount, 1f, 1f);
        label.text = isReady ? "QUEEN READY - RELEASE!" : "Queen Bee";
        if (!isReady) pulseTarget.localScale = Vector3.one;
    }

    // Gentle pulse while the Queen is ready, to tell the player to let go.
    private void Update()
    {
        if (!ready) return;
        float s = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseSize;
        pulseTarget.localScale = new Vector3(s, s, 1f);
    }
}
