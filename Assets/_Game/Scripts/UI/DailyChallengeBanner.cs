using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Main menu card for the online Daily Challenge. Starts the download (OnlineChallenge.Fetch)
// and shows one of: "Loading...", today's challenge level and bonus, "Done today", or a friendly
// offline message. Built in code; borrows the font and the rounded panel sprite from the menu.
public class DailyChallengeBanner : MonoBehaviour
{
    [SerializeField] private Vector2 size = new Vector2(820f, 150f);
    [SerializeField] private float topOffset = -510f;            // below the title
    [SerializeField] private Color panelColor = new Color(1f, 0.93f, 0.72f, 0.95f);
    [SerializeField] private Color headerColor = new Color(0.85f, 0.45f, 0.05f);
    [SerializeField] private Color bodyColor = new Color(0.35f, 0.22f, 0.08f);

    private TextMeshProUGUI header, body;

    private void Start()
    {
        Build();
        OnlineChallenge.OnChanged += Refresh;
        Refresh();
        StartCoroutine(OnlineChallenge.Fetch());   // does nothing if it already loaded this launch
    }

    private void OnDestroy() => OnlineChallenge.OnChanged -= Refresh;

    private void OnEnable() { if (header != null) Refresh(); }

    private void Build()
    {
        // Reuse the look of the menu: the honey pill's sprite and text font.
        Image pill = transform.Find("HoneyPill") != null ? transform.Find("HoneyPill").GetComponent<Image>() : null;
        TextMeshProUGUI sample = pill != null ? pill.GetComponentInChildren<TextMeshProUGUI>() : GetComponentInChildren<TextMeshProUGUI>();
        TMP_FontAsset font = sample != null ? sample.font : null;

        var card = UIBuild.Image(transform, "DailyChallenge", pill != null ? pill.sprite : null, panelColor, size, new Vector2(0f, topOffset));
        card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        header = UIBuild.Text(card.transform, "Header", "DAILY CHALLENGE", font, null, 40f, headerColor, new Vector2(size.x - 40f, 56f), new Vector2(0f, 32f));
        header.fontStyle = FontStyles.Bold;
        body = UIBuild.Text(card.transform, "Body", "", font, null, 36f, bodyColor, new Vector2(size.x - 40f, 60f), new Vector2(0f, -28f));
        body.enableAutoSizing = true;
        body.fontSizeMin = 22f;
        body.fontSizeMax = 36f;
    }

    private void Refresh()
    {
        if (body == null) return;
        switch (OnlineChallenge.State)
        {
            case OnlineChallenge.Status.Ready:
                var levels = GameCatalog.Instance.levels;
                string name = levels[OnlineChallenge.LevelNumber - 1].levelName;
                body.text = OnlineChallenge.DoneToday
                    ? "Done for today! Come back tomorrow."
                    : $"Win Level {OnlineChallenge.LevelNumber} ({name}) for +{OnlineChallenge.BonusHoney} honey";
                break;
            case OnlineChallenge.Status.Offline:
                body.text = "You are offline. Connect to the internet for today's challenge.";
                break;
            default:
                body.text = "Loading today's challenge...";
                break;
        }
    }
}
