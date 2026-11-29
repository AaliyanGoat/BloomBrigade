using TMPro;
using UnityEngine;

// Top bar: total stars won across all levels, e.g. "27 / 30". Pops when the number changes.
public class StarsLabel : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;

    private int shown = -1;
    private float pop;

    private void OnEnable() { SaveSystem.OnChanged += Refresh; Refresh(); }
    private void OnDisable() { SaveSystem.OnChanged -= Refresh; }

    private void Refresh()
    {
        int levels = GameCatalog.Instance.levels.Count, total = 0;
        for (int i = 0; i < levels; i++) total += SaveSystem.GetStars(i);
        if (shown >= 0 && total != shown) pop = 1f;
        shown = total;
        label.text = $"{total} / {levels * 3}";
    }

    private void Update()
    {
        if (pop <= 0f) return;
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 3f);
        label.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(pop * Mathf.PI));
    }
}
