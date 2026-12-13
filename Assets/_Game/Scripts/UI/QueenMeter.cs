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
        HealthBar.SetAmount(fill, fill.GetComponent<UnityEngine.UI.Image>(), amount);
        label.text = isReady ? ReadyText() : "Queen Bee";
        if (!isReady) pulseTarget.localScale = Vector3.one;
    }

    // Levels 1 and 2 teach the player to let go; from Level 3 on the meter just says she is ready.
    private static string ReadyText() =>
        GameManager.Instance != null && GameManager.Instance.LevelIndex >= 2 ? "QUEEN READY!" : "QUEEN READY - RELEASE!";

    // Gentle pulse while the Queen is ready, to tell the player to let go.
    private void Update()
    {
        if (!ready) return;
        label.text = launcher.IsQueued ? "QUEEN NEXT!" : ReadyText();   // waiting for the last Queen to finish
        float s = 1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseSize;
        pulseTarget.localScale = new Vector3(s, s, 1f);
    }
}
