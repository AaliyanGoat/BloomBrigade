using TMPro;
using UnityEngine;

// Big message in the middle of the screen: the level intro (name + hint) while Ready,
// and short warnings such as "The wasps grow stronger!" during play.
// During play the banner shrinks to a slim strip just above the Queen meter, over the hive's own
// end of the lane, so it never covers the wasps coming down from the nest.
public class BannerUI : MonoBehaviour
{
    [SerializeField] private WaspSpawner waspSpawner;
    [SerializeField] private GameObject banner;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI body;
    [SerializeField] private float messageTime = 2f;
    [SerializeField] private GameObject queenPortrait;   // shown when the Queen Bee is the one speaking

    [Header("Compact (during play)")]
    [SerializeField] private float compactY = -595f;                       // centre of the screen = 0
    [SerializeField] private Vector2 compactSize = new Vector2(860f, 124f);
    [SerializeField] private float compactTitleSize = 40f, compactBodySize = 26f;

    private float hideAt;
    private float importantUntil;
    private RectTransform frame, titleRect, bodyRect;
    private Vector2 bigPos, bigSize, bigTitlePos, bigBodyPos, bigBodySize;
    private float bigTitleSize, bigBodyFont;

    private void Awake()
    {
        frame = (RectTransform)banner.transform;
        titleRect = title.rectTransform; bodyRect = body.rectTransform;
        bigPos = frame.anchoredPosition; bigSize = frame.sizeDelta;
        bigTitlePos = titleRect.anchoredPosition; bigBodyPos = bodyRect.anchoredPosition; bigBodySize = bodyRect.sizeDelta;
        bigTitleSize = title.fontSize; bigBodyFont = body.fontSize;
    }

    private void Start()
    {
        GameManager.Instance.OnStateChanged += HandleState;
        waspSpawner.OnRamp += HandleRamp;
        FeedbackManager.Instance.Banner = this;
        HandleState(GameManager.Instance.State);
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleState;
        if (waspSpawner != null) waspSpawner.OnRamp -= HandleRamp;
    }

    // Ready: show the level name and its hint until the player starts. Other states: hide.
    private void HandleState(GameState state)
    {
        if (state == GameState.Ready)
        {
            LevelData level = GameManager.Instance.Level;
            // The Queen Bee guide says the hint herself; without her the banner shows it.
            string hint = GuideUI.Instance != null ? "" : level.HintForDevice;
            Show($"Level {level.levelNumber}: {level.levelName}", hint, float.MaxValue, false, false);
        }
        else banner.SetActive(false);
    }

    // Short message during play. An important one (e.g. "BIG WAVE!") is not replaced by a normal one
    // until it has been on screen for its full time.
    public void ShowMessage(string heading, string text, bool important = false, bool queen = false)
    {
        if (!important && importantUntil > Time.time) return;
        if (important) importantUntil = Time.time + messageTime;
        Show(heading, text, queen ? messageTime + 0.8f : messageTime, GameManager.Instance.State == GameState.Playing, queen);
    }

    private void HandleRamp(int step) => Show("The wasps grow stronger!", $"Wave power {step + 1}", messageTime, true, false);

    private void Show(string heading, string text, float duration, bool compact, bool queen)
    {
        Layout(compact, !string.IsNullOrEmpty(text));
        bool portrait = queen && compact && queenPortrait != null;
        if (queenPortrait != null) queenPortrait.SetActive(portrait);
        if (portrait)   // make room for her face on the left
        {
            titleRect.anchoredPosition += new Vector2(55f, 0f);
            bodyRect.anchoredPosition += new Vector2(55f, 0f);
            bodyRect.sizeDelta -= new Vector2(120f, 0f);
        }
        title.text = heading;
        body.text = text;
        body.gameObject.SetActive(!string.IsNullOrEmpty(text));
        banner.SetActive(true);
        hideAt = duration == float.MaxValue ? float.MaxValue : Time.time + duration;
    }

    // Big intro layout, or the slim strip used during play.
    private void Layout(bool compact, bool hasBody = true)
    {
        if (!compact)
        {
            frame.anchoredPosition = bigPos;
            frame.sizeDelta = hasBody ? bigSize : new Vector2(bigSize.x, 140f);   // title only: a short banner
            titleRect.anchoredPosition = hasBody ? bigTitlePos : Vector2.zero; title.fontSize = bigTitleSize;
            bodyRect.anchoredPosition = bigBodyPos; bodyRect.sizeDelta = bigBodySize; body.fontSize = bigBodyFont;
            return;
        }
        frame.anchoredPosition = new Vector2(0f, compactY); frame.sizeDelta = compactSize;
        titleRect.anchoredPosition = new Vector2(0f, 24f); title.fontSize = compactTitleSize;
        bodyRect.anchoredPosition = new Vector2(0f, -30f); bodyRect.sizeDelta = new Vector2(compactSize.x - 30f, 50f); body.fontSize = compactBodySize;
    }

    private void Update()
    {
        if (banner.activeSelf && Time.time >= hideAt) banner.SetActive(false);
    }
}
