using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Daily honey gift: the first time the main menu opens on a new day, a popup gives free honey.
// Coming back on the next day grows the streak (7 days, bigger gift each day); missing a day starts again at day 1.
// Built in code on top of the menu canvas. Lives on an object in the Menu scene that holds the art.
public class DailyGift : MonoBehaviour
{
    [SerializeField] private Sprite panelSprite;     // rounded 9-slice
    [SerializeField] private Sprite circleSprite;
    [SerializeField] private Sprite honeyIcon;
    [SerializeField] private TMP_FontAsset titleFont;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Material outlinedText;

    public static readonly int[] Gifts = { 50, 75, 100, 150, 200, 250, 400 };   // day 1 .. day 7

    private static DailyGift instance;
    private GameObject root;
    private RectTransform card, jar;
    private bool closing;

    public static bool IsOpen => instance != null && instance.root != null && instance.root.activeSelf;

    private void Awake() => instance = this;
    private void OnDestroy() { if (instance == this) instance = null; }

    private static string Today => DateTime.Now.ToString("yyyy-MM-dd");
    private static string Yesterday => DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
    public static bool Ready => SaveSystem.Data.lastGiftDay != Today;

    // The streak day this gift counts as (1..7).
    public static int NextDay
    {
        get
        {
            var d = SaveSystem.Data;
            if (d.lastGiftDay == Yesterday) return d.giftStreak % Gifts.Length + 1;
            return 1;
        }
    }

    public static void TryShow(Transform parent)
    {
        if (instance == null || !Ready || IsOpen) return;
        instance.Open(parent.GetComponentInParent<Canvas>().transform);
    }

    public static void CloseOpen() { if (IsOpen) instance.Collect(); }

    private void Open(Transform canvas)
    {
        int day = NextDay;
        int honey = Gifts[day - 1];
        if (root != null) Destroy(root);
        closing = false;

        root = UIBuild.Stretch(canvas, "DailyGift").gameObject;
        root.transform.SetAsLastSibling();
        var dim = root.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.6f);   // blocks taps on the menu behind

        card = UIBuild.Image(root.transform, "Card", panelSprite, new Color(1f, 0.93f, 0.72f), new Vector2(860f, 980f), new Vector2(0f, 40f)).rectTransform;
        UIBuild.Image(card, "Header", panelSprite, new Color(1f, 0.72f, 0.12f), new Vector2(860f, 190f), new Vector2(0f, 395f));
        UIBuild.Text(card, "Title", "DAILY GIFT!", titleFont, null, 92f, Color.white, new Vector2(820f, 160f), new Vector2(0f, 400f));

        UIBuild.Image(card, "Glow", circleSprite, new Color(1f, 0.85f, 0.3f, 0.45f), new Vector2(380f, 380f), new Vector2(0f, 130f));
        jar = UIBuild.Image(card, "Jar", honeyIcon, Color.white, new Vector2(300f, 300f), new Vector2(0f, 130f)).rectTransform;
        jar.GetComponent<Image>().preserveAspect = true;

        UIBuild.Text(card, "Amount", "+" + honey + " honey", font, outlinedText, 84f, new Color(1f, 0.78f, 0.1f), new Vector2(820f, 110f), new Vector2(0f, -90f));
        UIBuild.Text(card, "Streak", day == 1 ? "Come back tomorrow for a bigger gift!" : "Day " + day + " in a row - keep it going!",
                     font, null, 40f, new Color(0.45f, 0.3f, 0.1f), new Vector2(800f, 60f), new Vector2(0f, -175f));

        // Seven dots: the days of the streak (filled up to today).
        for (int i = 0; i < Gifts.Length; i++)
        {
            bool done = i < day;
            var dot = UIBuild.Image(card, "Day" + (i + 1), circleSprite, done ? new Color(1f, 0.72f, 0.12f) : new Color(0.8f, 0.72f, 0.55f),
                                    new Vector2(84f, 84f), new Vector2((i - 3) * 104f, -265f));
            UIBuild.Text(dot.transform, "N", (i + 1).ToString(), font, null, 38f, done ? Color.white : new Color(0.55f, 0.45f, 0.3f), new Vector2(84f, 84f), Vector2.zero);
        }

        UIBuild.Button(card, "Collect", panelSprite, new Color(0.3f, 0.75f, 0.25f), "Collect!", font, outlinedText,
                       new Vector2(520f, 140f), new Vector2(0f, -400f), Collect);

        var confetti = UIBuild.Stretch(root.transform, "Confetti").gameObject.AddComponent<UIConfetti>();
        StartCoroutine(PopIn(confetti));
    }

    private IEnumerator PopIn(UIConfetti confetti)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayReward();
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            float p = t / 0.35f;
            card.localScale = Vector3.one * (p < 0.7f ? Mathf.Lerp(0.3f, 1.08f, p / 0.7f) : Mathf.Lerp(1.08f, 1f, (p - 0.7f) / 0.3f));
            yield return null;
        }
        card.localScale = Vector3.one;
        confetti.Burst();
        while (root != null && !closing)
        {
            jar.localRotation = Quaternion.Euler(0f, 0f, 8f * Mathf.Sin(Time.unscaledTime * 3f));
            jar.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 5f));
            yield return null;
        }
    }

    // Pay the honey, remember the day, and shrink away.
    private void Collect()
    {
        if (closing || root == null) return;
        closing = true;
        int day = NextDay;
        SaveSystem.Data.lastGiftDay = Today;
        SaveSystem.Data.giftStreak = day;
        PlayerStats.AddHoney(Gifts[day - 1]);   // also saves
        if (AudioManager.Instance != null) AudioManager.Instance.PlayBuy();
        Haptics.Medium();
        StartCoroutine(Close());
    }

    private IEnumerator Close()
    {
        for (float t = 0f; t < 0.25f; t += Time.unscaledDeltaTime)
        {
            card.localScale = Vector3.one * Mathf.Lerp(1f, 0f, t / 0.25f);
            yield return null;
        }
        Destroy(root);
        root = null;
    }
}
