using TMPro;
using UnityEngine;

// Kill streak: every wasp knocked out within comboWindow seconds of the last one adds 1 to the combo.
// The HUD label shows "Combo x12" and pops on each kill; every 10 kills pays bonus honey with a big
// gold pop on the lane. The streak ends when no wasp falls for comboWindow seconds.
public class ComboCounter : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI label;   // HUD text, hidden until the combo reaches minShow
    [SerializeField] private HoneyCounter honey;
    [SerializeField] private float comboWindow = 1.5f;
    [SerializeField] private int minShow = 3;          // small streaks are not worth showing
    [SerializeField] private int milestone = 10;       // every 10 kills: honey + big pop
    [SerializeField] private float popScale = 1.35f;

    private int combo;
    private float lastKillTime = -99f;
    private float pop;   // 1 right after a kill, falls to 0: drives the label's scale punch

    private void Start()
    {
        FeedbackManager.Instance.OnWaspKilled += HandleKill;
        GameManager.Instance.OnStateChanged += HandleStateChanged;
        label.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (FeedbackManager.Instance != null) FeedbackManager.Instance.OnWaspKilled -= HandleKill;
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    // A new run or the end of a run clears the streak.
    private void HandleStateChanged(GameState state)
    {
        if (state != GameState.Playing && state != GameState.Paused) EndCombo();
    }

    private void HandleKill(Vector3 position)
    {
        if (GameManager.Instance.State != GameState.Playing) return;
        combo = Time.time - lastKillTime <= comboWindow ? combo + 1 : 1;
        lastKillTime = Time.time;
        pop = 1f;
        Missions.Best(MissionType.ReachCombo, combo);

        if (combo % milestone == 0)
        {
            int bonus = combo / 2;   // x10 = +5 honey, x20 = +10, x30 = +15...
            honey.Add(bonus);
            FeedbackManager.Instance.ComboPop(position, combo, bonus);
        }

        if (combo >= minShow)
        {
            label.gameObject.SetActive(true);
            label.text = $"Combo x{combo}";
            // Colour warms up as the streak grows: white -> gold -> orange.
            label.color = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.1f), Mathf.Clamp01(combo / 40f));
        }
    }

    // Scale punch after each kill, and the streak ends after comboWindow with no kill.
    private void Update()
    {
        if (combo > 0 && Time.time - lastKillTime > comboWindow) EndCombo();
        if (!label.gameObject.activeSelf) return;
        pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 5f);
        label.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, popScale, pop);
        // Fade out in the last part of the window, as a hint that the streak is about to end.
        float left = 1f - Mathf.Clamp01((Time.time - lastKillTime) / comboWindow);
        Color c = label.color; c.a = Mathf.Clamp01(left * 3f); label.color = c;
    }

    private void EndCombo()
    {
        combo = 0;
        if (label != null) label.gameObject.SetActive(false);
    }
}
