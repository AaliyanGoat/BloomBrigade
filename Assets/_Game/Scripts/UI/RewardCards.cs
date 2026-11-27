using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// After a win: three face-down cards fly in, flip over one by one, and the player picks one.
// A card can be a free upgrade level, a special bee (unlock or level up) or a jar of honey.
// Everything runs on real time, because the finish camera may still be in slow motion.
public class RewardCards : MonoBehaviour
{
    // One possible reward. "apply" gives it to the player.
    public class Option
    {
        public string badge, title, description, level;
        public Sprite icon;
        public Color color;
        public bool rare;               // special bees: they flip last, with extra sparkle
        public Action apply;
    }

    [Serializable] public class IconEntry { public string id; public Sprite sprite; }

    [SerializeField] private CanvasGroup screen;          // dark backdrop + everything on it
    [SerializeField] private RectTransform title;         // "Pick a reward!"
    [SerializeField] private RewardCardView[] cards;      // exactly 3
    [SerializeField] private Image glow;                  // soft light behind the chosen card
    [SerializeField] private UIConfetti confetti;
    [SerializeField] private TextMeshProUGUI gotText;     // "Armored Bee unlocked!"
    [SerializeField] private List<IconEntry> icons = new List<IconEntry>();
    [SerializeField] private Color upgradeColor = new Color(0.55f, 0.85f, 0.45f);
    [SerializeField] private Color honeyColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] private float cardSpacing = 330f;

    private int picked = -1;
    private int hovered = -1;
    private bool choosing;
    private Vector2[] slots;

    private void Awake()
    {
        screen.gameObject.SetActive(false);
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;   // copy for the lambda
            cards[i].button.onClick.AddListener(() => { if (choosing) picked = index; });
        }
    }

    private Sprite IconFor(string id)
    {
        foreach (IconEntry e in icons) if (e.id == id) return e.sprite;
        return null;
    }

    // ---------- choosing which 3 cards to offer ----------

    private List<Option> BuildOptions(int levelNumber)
    {
        var catalog = GameCatalog.Instance;
        var upgrades = new List<Option>();
        foreach (UpgradeData u in catalog.Upgrades)
        {
            if (PlayerStats.IsMaxed(u)) continue;
            UpgradeData upgrade = u;   // copy for the lambda
            int level = PlayerStats.LevelOf(u);
            upgrades.Add(new Option
            {
                badge = "FREE UPGRADE", title = u.upgradeName, description = u.description,
                level = $"Level {level} > {level + 1}", icon = IconFor(u.id), color = upgradeColor,
                apply = () => { SaveSystem.SetUpgradeLevel(upgrade.id, PlayerStats.LevelOf(upgrade) + 1); SaveSystem.Save(); }
            });
        }

        var specials = new List<Option>();
        AddSpecial(specials, SpecialBees.ArmoredId, "Armored Bee", SpecialBees.ArmoredLevel, SpecialBees.ArmoredColor,
            l => $"Every {13 - l}th bee is armored: it takes 3 wasp hits and hits the nest for 3");
        AddSpecial(specials, SpecialBees.BomberId, "Bomber Bee", SpecialBees.BomberLevel, SpecialBees.BomberColor,
            l => $"Every {20 - 2 * l}th bee is a bomber: it blows up and knocks out nearby wasps");

        int honey = 60 + 40 * levelNumber;
        var honeyOption = new Option
        {
            badge = "HONEY", title = "Honey jar", description = $"+{honey} honey for the shop",
            level = "", icon = IconFor("honey"), color = honeyColor, apply = () => PlayerStats.AddHoney(honey)
        };

        // One special bee card if any is left (so they are easy to find), then fill up at random.
        var result = new List<Option>();
        Shuffle(specials); Shuffle(upgrades);
        if (specials.Count > 0) { result.Add(specials[0]); specials.RemoveAt(0); }
        var rest = new List<Option>(upgrades); rest.AddRange(specials); rest.Add(honeyOption);
        Shuffle(rest);
        while (result.Count < cards.Length && rest.Count > 0) { result.Add(rest[0]); rest.RemoveAt(0); }
        while (result.Count < cards.Length) result.Add(honeyOption);   // everything maxed: honey
        Shuffle(result);
        return result;
    }

    private void AddSpecial(List<Option> list, string id, string name, int level, Color color, Func<int, string> describe)
    {
        if (level >= SpecialBees.MaxLevel) return;
        list.Add(new Option
        {
            badge = "SPECIAL BEE", title = name, rare = true, color = color, icon = IconFor(id),
            level = level == 0 ? "NEW!" : $"Level {level} > {level + 1}",
            description = describe(level + 1),
            apply = () => SpecialBees.LevelUp(id)
        });
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // ---------- the show ----------

    // ResultPanel runs this (yield return) before it slides in.
    public IEnumerator Play(int levelNumber)
    {
        List<Option> options = BuildOptions(levelNumber);
        picked = -1; hovered = -1; choosing = false;
        slots = new Vector2[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            slots[i] = new Vector2((i - 1) * cardSpacing, -40f);
            cards[i].Fill(options[i]);
            cards[i].ShowFront(false);
            cards[i].button.interactable = false;
            cards[i].Rect.localScale = Vector3.one;
            SetAlpha(cards[i], 1f);
        }
        glow.gameObject.SetActive(false);
        gotText.gameObject.SetActive(false);
        screen.gameObject.SetActive(true);

        // 1. Backdrop fades in and the title drops in with a bounce.
        yield return Tween(0.25f, t => screen.alpha = t);
        Vector2 titleHome = title.anchoredPosition;
        yield return Tween(0.35f, t => title.anchoredPosition = titleHome + Vector2.up * (300f * (1f - EaseOutBack(t))));

        // 2. Cards fly up from below, tilted, one after another.
        for (int i = 0; i < cards.Length; i++) StartCoroutine(FlyIn(cards[i], slots[i], i * 0.12f));
        yield return Wait(0.12f * cards.Length + 0.45f);

        // 3. Flip them over; rare (special bee) cards last, with a bigger pop.
        var order = new List<int> { 0, 1, 2 };
        order.Sort((a, b) => options[a].rare.CompareTo(options[b].rare));
        foreach (int i in order) yield return Flip(cards[i], options[i].rare);

        // 4. Choose: cards bob gently, the one under the pointer grows.
        choosing = true;
        foreach (RewardCardView c in cards) c.button.interactable = true;
        while (picked < 0) { Idle(); yield return null; }
        choosing = false;
        foreach (RewardCardView c in cards) c.button.interactable = false;

        // 5. Give the reward and celebrate.
        Option chosen = options[picked];
        chosen.apply();
        if (AudioManager.Instance != null) AudioManager.Instance.PlayReward();
        yield return Celebrate(cards[picked], chosen);

        // 6. Everything fades away; the result screen comes next.
        yield return Tween(0.3f, t => screen.alpha = 1f - t);
        title.anchoredPosition = titleHome;
        screen.gameObject.SetActive(false);
    }

    private IEnumerator FlyIn(RewardCardView card, Vector2 slot, float delay)
    {
        yield return Wait(delay);
        Vector2 start = slot + new Vector2(0f, -1300f);
        float tilt = UnityEngine.Random.Range(-25f, 25f);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayClick();
        yield return Tween(0.45f, t =>
        {
            float e = EaseOutBack(t);
            card.Rect.anchoredPosition = Vector2.LerpUnclamped(start, slot, e);
            card.Rect.localRotation = Quaternion.Euler(0f, 0f, tilt * (1f - t));
        });
    }

    // Squash to nothing on X, swap to the front, grow back with an overshoot.
    private IEnumerator Flip(RewardCardView card, bool rare)
    {
        yield return Tween(0.11f, t => card.Rect.localScale = new Vector3(1f - t, 1f + 0.08f * t, 1f));
        card.ShowFront(true);
        if (AudioManager.Instance != null) { if (rare) AudioManager.Instance.PlayBuy(); else AudioManager.Instance.PlayClick(); }
        float pop = rare ? 0.3f : 0.12f;
        yield return Tween(0.22f, t =>
        {
            float x = EaseOutBack(t);
            float bump = 1f + pop * Mathf.Sin(t * Mathf.PI);
            card.Rect.localScale = new Vector3(x * bump, bump, 1f);
        });
        card.Rect.localScale = Vector3.one;
        if (rare) yield return Wait(0.15f);
    }

    // Gentle bob and hover grow while the player decides.
    private void Idle()
    {
        hovered = -1;
        Vector2 pointer = Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
        for (int i = 0; i < cards.Length; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(cards[i].Rect, pointer, null)) hovered = i;

        float time = Time.unscaledTime;
        for (int i = 0; i < cards.Length; i++)
        {
            RectTransform r = cards[i].Rect;
            r.anchoredPosition = slots[i] + Vector2.up * (Mathf.Sin(time * 2.2f + i * 1.3f) * 10f);
            r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.7f + i) * 2f);
            float target = i == hovered ? 1.1f : 1f;
            r.localScale = Vector3.one * Mathf.Lerp(r.localScale.x, target, Time.unscaledDeltaTime * 12f);
        }
    }

    // The chosen card goes to the centre, spins, grows and glows; the others fall away.
    private IEnumerator Celebrate(RewardCardView card, Option chosen)
    {
        for (int i = 0; i < cards.Length; i++)
            if (cards[i] != card) StartCoroutine(FallAway(cards[i]));

        Vector2 from = card.Rect.anchoredPosition;
        Vector2 to = new Vector2(0f, -20f);
        card.Rect.SetAsLastSibling();
        glow.gameObject.SetActive(true);
        glow.color = new Color(chosen.color.r, chosen.color.g, chosen.color.b, 0f);
        glow.rectTransform.SetSiblingIndex(card.Rect.GetSiblingIndex());   // just behind the card
        glow.rectTransform.anchoredPosition = to;

        yield return Tween(0.6f, t =>
        {
            float e = EaseOutBack(t);
            card.Rect.anchoredPosition = Vector2.LerpUnclamped(from, to, e);
            // One full turn around Y, faked with X scale (UI has no depth), ending bigger.
            float spin = Mathf.Cos(t * Mathf.PI * 2f);
            float size = Mathf.Lerp(1f, 1.3f, e);
            card.Rect.localScale = new Vector3(spin * size, size, 1f);
            card.Rect.localRotation = Quaternion.identity;
            glow.color = new Color(chosen.color.r, chosen.color.g, chosen.color.b, 0.75f * t);
            glow.rectTransform.localScale = Vector3.one * (0.3f + 0.6f * t);
        });
        card.Rect.localScale = Vector3.one * 1.3f;
        if (confetti != null) confetti.Burst();

        gotText.gameObject.SetActive(true);
        gotText.text = chosen.badge == "SPECIAL BEE"
            ? (chosen.level == "NEW!" ? chosen.title + " unlocked!" : chosen.title + " levelled up!")
            : chosen.badge == "HONEY" ? "Honey added!" : chosen.title + " upgraded!";
        // Glow keeps turning while the text pops in.
        yield return Tween(1.6f, t =>
        {
            glow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, t * 120f);
            gotText.rectTransform.localScale = Vector3.one * EaseOutBack(Mathf.Min(1f, t * 4f));
            card.Rect.localScale = Vector3.one * (1.3f + 0.04f * Mathf.Sin(t * 12f));
        });
    }

    private IEnumerator FallAway(RewardCardView card)
    {
        Vector2 from = card.Rect.anchoredPosition;
        float spin = UnityEngine.Random.Range(-40f, 40f);
        yield return Tween(0.5f, t =>
        {
            card.Rect.anchoredPosition = from + new Vector2(0f, -900f * t * t);
            card.Rect.localRotation = Quaternion.Euler(0f, 0f, spin * t);
            SetAlpha(card, 1f - t);
        });
    }

    private static void SetAlpha(RewardCardView card, float alpha)
    {
        var group = card.GetComponent<CanvasGroup>();
        if (group != null) group.alpha = alpha;
    }

    // ---------- small helpers ----------

    // Runs step(0..1) over the given real-time seconds, ending exactly on 1.
    private static IEnumerator Tween(float seconds, Action<float> step)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            step(t / seconds);
            yield return null;
        }
        step(1f);
    }

    private static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
    }

    // Overshoots a little past 1 and settles back: a springy "pop".
    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float p = t - 1f;
        return 1f + c3 * p * p * p + c1 * p * p;
    }
}
