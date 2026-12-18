using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Win / Lose screen: slides in after resultDelay with stars, time, honey earned,
// the optional "Watch an ad for 2x honey" button, and Retry / Next / Shop / Menu.
public class ResultPanel : MonoBehaviour
{
    [SerializeField] private RectTransform panel;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI detailText;
    [SerializeField] private Image[] stars;
    [SerializeField] private Color starOn = new Color(1f, 0.8f, 0.1f);
    [SerializeField] private Color starOff = new Color(0.25f, 0.22f, 0.3f, 0.85f);   // dark grey: clearly "not earned"
    [SerializeField] private Button adButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private MockAdPanel mockAd;
    [SerializeField] private float resultDelay = 1f;
    [SerializeField] private float slideTime = 0.35f;
    [SerializeField] private float starPopTime = 0.25f;
    [SerializeField] private float hiddenOffsetY = -1400f;
    [SerializeField] private TextMeshProUGUI newBestText;   // "NEW BEST!" tag, hidden unless a record was beaten
    [SerializeField] private UIConfetti confetti;
    [SerializeField] private RewardCards rewardCards;       // pick-one-of-three after a win
    [SerializeField] private float countUpTime = 0.8f;

    private int shownHoney;   // honey number while it counts up

    private Vector2 shownPosition;

    // Remember the on-screen position and start hidden.
    private void Awake()
    {
        shownPosition = panel.anchoredPosition;
        panel.gameObject.SetActive(false);
    }

    // Wire every button to the GameManager and listen for the end of a run.
    private void Start()
    {
        GameManager game = GameManager.Instance;
        retryButton.onClick.AddListener(game.Restart);
        nextButton.onClick.AddListener(game.NextLevel);
        shopButton.onClick.AddListener(game.GoToShop);
        menuButton.onClick.AddListener(game.GoToMenu);
        adButton.onClick.AddListener(() => mockAd.Show(OnAdFinished));
        game.OnStateChanged += HandleStateChanged;
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    // Won or Lost: show after the delay. Anything else: hide at once.
    private void HandleStateChanged(GameState state)
    {
        StopAllCoroutines();
        if (state == GameState.Won || state == GameState.Lost)
            StartCoroutine(ShowAfterDelay(state == GameState.Won));
        else
            panel.gameObject.SetActive(false);
    }

    private IEnumerator ShowAfterDelay(bool won)
    {
        yield return new WaitForSecondsRealtime(resultDelay);   // real time: the finish camera runs in slow motion

        GameManager game = GameManager.Instance;
        // A win first shows the reward cards; the result screen waits until one is picked.
        if (won && rewardCards != null) yield return rewardCards.Play(game.Level.levelNumber);
        // The last level: the victory page (the game's ending) comes before the results.
        if (won && !game.HasNextLevel && VictoryScreen.Instance != null) yield return VictoryScreen.Instance.Play();
        titleText.text = won ? "Nest destroyed!" : "Hive destroyed!";
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].color = i < game.StarsEarned ? starOn : starOff;
            stars[i].rectTransform.localScale = i < game.StarsEarned ? Vector3.zero : Vector3.one;   // earned stars pop in later
        }
        shownHoney = 0;
        RefreshDetails();
        if (newBestText != null) newBestText.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(won && game.HasNextLevel);
        adButton.gameObject.SetActive(game.HoneyEarned > 0);
        adButton.interactable = true;
        if (won) FeedbackManager.Instance.Win(); else FeedbackManager.Instance.Lose();
        if (won && confetti != null) confetti.Burst();

        panel.gameObject.SetActive(true);
        Vector2 hidden = shownPosition + Vector2.up * hiddenOffsetY;
        for (float t = 0f; t < slideTime; t += Time.unscaledDeltaTime)
        {
            float eased = 1f - Mathf.Pow(1f - t / slideTime, 3f);
            panel.anchoredPosition = Vector2.LerpUnclamped(hidden, shownPosition, eased);
            yield return null;
        }
        panel.anchoredPosition = shownPosition;

        // Earned stars pop in one after another: 0 -> 1.3 -> 1, with a tick sound each.
        for (int i = 0; i < game.StarsEarned && i < stars.Length; i++)
        {
            for (float t = 0f; t < starPopTime; t += Time.unscaledDeltaTime)
            {
                float p = t / starPopTime;
                float s = p < 0.6f ? Mathf.Lerp(0f, 1.3f, p / 0.6f) : Mathf.Lerp(1.3f, 1f, (p - 0.6f) / 0.4f);
                stars[i].rectTransform.localScale = Vector3.one * s;
                yield return null;
            }
            stars[i].rectTransform.localScale = Vector3.one;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        }

        // Honey counts up from 0 to what was earned.
        int earned = game.HoneyEarned;
        for (float t = 0f; t < countUpTime && earned > 0; t += Time.unscaledDeltaTime)
        {
            shownHoney = Mathf.RoundToInt(earned * (t / countUpTime));
            RefreshDetails();
            yield return null;
        }
        shownHoney = -1;   // -1 = show the real numbers
        RefreshDetails();

        // A new record: the tag pops in and keeps gently pulsing.
        if (won && game.NewBest && newBestText != null)
        {
            newBestText.gameObject.SetActive(true);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayReward();
            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float pop = Mathf.Min(1f, t / 0.2f);
                newBestText.rectTransform.localScale = Vector3.one * pop * (1f + 0.08f * Mathf.Sin(t * 6f));
                yield return null;
            }
        }
    }

    // Time, honey this run (x2 after the ad) and the bank total.
    private void RefreshDetails()
    {
        GameManager game = GameManager.Instance;
        int earned = game.AdRewardClaimed ? game.HoneyEarned * 2 : game.HoneyEarned;
        string bonus = game.AdRewardClaimed ? "  (x2!)" : "";
        // While counting up, the total also counts up so the two numbers move together.
        int total = PlayerStats.Honey;
        if (shownHoney >= 0) { total = total - earned + shownHoney; earned = shownHoney; }
        string challenge = game.ChallengeBonus > 0 ? $"\nDaily challenge +{game.ChallengeBonus}" : "";
        detailText.text = $"Time {HudController.FormatTime(game.ElapsedTime)}\nHoney earned {earned}{bonus}{challenge}\nHoney total {total}";
    }

    // The ad ran to the end: pay the reward once and grey out the button.
    private void OnAdFinished()
    {
        GameManager.Instance.ClaimAdReward();
        adButton.interactable = false;
        shownHoney = -1;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayReward();
        RefreshDetails();
    }
}
