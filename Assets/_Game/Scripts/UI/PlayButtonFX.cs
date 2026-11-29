using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Makes Play the "hero" button: a soft glow behind it breathes, a light shine sweeps across it
// every few seconds, and a small line under the label says which level is next.
public class PlayButtonFX : MonoBehaviour
{
    [SerializeField] private Image glow;                 // soft light behind the button
    [SerializeField] private RectTransform shine;        // white slanted bar inside the button (masked)
    [SerializeField] private TextMeshProUGUI nextLevel;  // "Level 5 - Royal Nest"
    [SerializeField] private float shineEvery = 3f;
    [SerializeField] private float shineTime = 0.6f;
    [SerializeField] private float shineTravel = 800f;   // pixels from left to right

    private float shineTimer;

    private void OnEnable()
    {
        shineTimer = shineEvery - 1f;   // first shine soon after the menu opens
        nextLevel.text = NextLevelText();
    }

    // The first unlocked level without stars; if all are done, the last one unlocked.
    private static string NextLevelText()
    {
        var levels = GameCatalog.Instance.levels;
        int unlocked = Mathf.Clamp(SaveSystem.Data.unlockedLevel, 1, levels.Count);
        int next = unlocked - 1;
        for (int i = 0; i < unlocked; i++)
            if (SaveSystem.GetStars(i) == 0) { next = i; break; }
        return $"Level {next + 1} - {levels[next].levelName}";
    }

    private void Update()
    {
        float time = Time.unscaledTime;
        // Glow: breathes in size and brightness.
        float b = 0.5f + 0.5f * Mathf.Sin(time * 2.4f);
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, Mathf.Lerp(0.25f, 0.6f, b));
        glow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.08f, b);

        // Shine: waits, then sweeps across once.
        shineTimer += Time.unscaledDeltaTime;
        if (shineTimer >= shineEvery) shineTimer = 0f;
        float p = Mathf.Clamp01(shineTimer / shineTime);
        shine.anchoredPosition = new Vector2(Mathf.Lerp(-shineTravel / 2f, shineTravel / 2f, p), 0f);
        shine.gameObject.SetActive(shineTimer < shineTime);
    }
}
