using TMPro;
using UnityEngine;

// HUD bar for the Wasp Empress: appears when she arrives, slides smoothly as she loses health,
// says SHIELD while her shield is up, and hides when she falls.
public class BossBar : MonoBehaviour
{
    [SerializeField] private GameObject root;
    [SerializeField] private RectTransform fill;   // pivot on the left, scaled on X
    [SerializeField] private TextMeshProUGUI label;

    private float shown = 1f;

    private void Update()
    {
        EmpressBoss boss = EmpressBoss.Current;
        if (boss == null || boss.MaxHealth <= 0) { if (root.activeSelf) root.SetActive(false); return; }
        if (!root.activeSelf) { root.SetActive(true); shown = 1f; }
        float target = Mathf.Clamp01((float)boss.Health / boss.MaxHealth);
        shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 1.5f);
        HealthBar.SetAmount(fill, fill.GetComponent<UnityEngine.UI.Image>(), shown);
        label.text = boss.Shielded ? "WASP EMPRESS  -  SHIELD!" : $"WASP EMPRESS  {boss.Health} / {boss.MaxHealth}";
    }
}
