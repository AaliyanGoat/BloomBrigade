using TMPro;
using UnityEngine;

// Big message in the middle of the screen: the level intro (name + hint) while Ready,
// and short warnings such as "The wasps grow stronger!" during play.
public class BannerUI : MonoBehaviour
{
    [SerializeField] private WaspSpawner waspSpawner;
    [SerializeField] private GameObject banner;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI body;
    [SerializeField] private float messageTime = 2f;

    private float hideAt;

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
            Show($"Level {level.levelNumber}: {level.levelName}", level.hint, float.MaxValue);
        }
        else banner.SetActive(false);
    }

    // Short message during play. An important one (e.g. "BIG WAVE!") is not replaced by a normal one
    // until it has been on screen for its full time.
    public void ShowMessage(string heading, string text, bool important = false)
    {
        if (!important && importantUntil > Time.time) return;
        if (important) importantUntil = Time.time + messageTime;
        Show(heading, text, messageTime);
    }

    private float importantUntil;

    private void HandleRamp(int step) => Show("The wasps grow stronger!", $"Wave power {step + 1}", messageTime);

    private void Show(string heading, string text, float duration)
    {
        title.text = heading;
        body.text = text;
        body.gameObject.SetActive(!string.IsNullOrEmpty(text));
        banner.SetActive(true);
        hideAt = duration == float.MaxValue ? float.MaxValue : Time.time + duration;
    }

    private void Update()
    {
        if (banner.activeSelf && Time.time >= hideAt) banner.SetActive(false);
    }
}
