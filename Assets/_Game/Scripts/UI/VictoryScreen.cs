using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The ending: after Level 15 is won and the reward card is picked, a full victory page opens:
// "CONGRATULATIONS! You have beaten all the wasps!", the Queen Bee next to the fallen Empress,
// the player's totals (stars, levels, honey), confetti, and the Queen's thank-you lines to tap through.
// The first time it is the full story ending (and it tells the player Hard Mode is now open);
// after that she says one short line. Continue goes on to the normal results; Main Menu leaves.
// Built in code on the Game canvas; ResultPanel waits for Play() to finish.
public class VictoryScreen : MonoBehaviour
{
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Sprite circleSprite;
    [SerializeField] private Sprite queenSprite;
    [SerializeField] private Sprite waspSprite;
    [SerializeField] private Sprite starSprite;
    [SerializeField] private TMP_FontAsset titleFont;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Material outlinedText;
    [SerializeField] private float lettersPerSecond = 45f;

    private static readonly string[] FirstEnding =
    {
        "You did it, keeper! The Wasp Empress has fallen and her swarms are flying home.",
        "Look - the flowers are opening again, all across the meadow.",
        "Thank you. Bloom Hive will sing about you for a hundred summers!",
        "And one more thing... HARD MODE is now open on the world map. Are you brave enough?"
    };
    private static readonly string[] Replay = { "The Empress falls again! The meadow is safe, thanks to you." };

    public static VictoryScreen Instance { get; private set; }
    public static bool IsOpen => Instance != null && Instance.root != null;

    private GameObject root;
    private TextMeshProUGUI line, tapHint;
    private RectTransform rays, queen, title, buttons;
    private UIConfetti confetti;
    private bool tapped, done, toMenu;

    private void Awake() => Instance = this;
    private void OnDestroy() { if (Instance == this) Instance = null; }

    // Called by ResultPanel on the last level's win. Returns when the player presses Continue.
    public IEnumerator Play()
    {
        bool first = !SaveSystem.Data.endingSeen;
        Build();
        done = toMenu = false;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayReward();
        Haptics.Heavy();

        // Fade the page in, then pop the title.
        var group = root.GetComponent<CanvasGroup>();
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) { group.alpha = t / 0.6f; yield return null; }
        group.alpha = 1f;
        yield return Pop(title, 0.4f);
        confetti.Burst();
        yield return Pop(queen, 0.35f);

        // The Queen talks: tap to finish the typing, tap again for the next line.
        foreach (string text in first ? FirstEnding : Replay)
        {
            tapped = false;
            tapHint.gameObject.SetActive(false);
            for (float typed = 0f; typed < text.Length && !tapped; typed += lettersPerSecond * Time.unscaledDeltaTime)
            {
                line.text = text.Substring(0, (int)typed);
                yield return null;
            }
            line.text = text;
            tapped = false;
            tapHint.gameObject.SetActive(true);
            while (!tapped) yield return null;
            confetti.Burst();
        }
        tapHint.gameObject.SetActive(false);
        if (first) { SaveSystem.Data.endingSeen = true; SaveSystem.Save(); }

        buttons.gameObject.SetActive(true);
        yield return Pop(buttons, 0.3f);
        while (!done) yield return null;

        if (toMenu) { GameManager.Instance.GoToMenu(); yield break; }
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) { group.alpha = 1f - t / 0.35f; yield return null; }
        Destroy(root);
        root = null;
    }

    private void Update()
    {
        if (root == null) return;
        rays.Rotate(0f, 0f, -12f * Time.unscaledDeltaTime);
        queen.localRotation = Quaternion.Euler(0f, 0f, 4f * Mathf.Sin(Time.unscaledTime * 2.5f));
        if (KeyboardInput.FirePressedThisFrame) tapped = true;
        if (KeyboardInput.BackPressedThisFrame) { if (buttons.gameObject.activeSelf) done = true; else tapped = true; }
    }

    private static IEnumerator Pop(RectTransform target, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float p = t / seconds;
            target.localScale = Vector3.one * (p < 0.7f ? Mathf.Lerp(0f, 1.12f, p / 0.7f) : Mathf.Lerp(1.12f, 1f, (p - 0.7f) / 0.3f));
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    // ---------- building the page ----------
    private void Build()
    {
        if (root != null) Destroy(root);
        root = UIBuild.Stretch(transform, "VictoryPage").gameObject;
        root.AddComponent<CanvasGroup>().alpha = 0f;

        // Background: night blue at the top to warm gold at the bottom (a 1 x 2 texture, stretched).
        var bg = UIBuild.Stretch(root.transform, "Background").gameObject.AddComponent<RawImage>();
        var tex = new Texture2D(1, 2) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        tex.SetPixel(0, 0, new Color(0.98f, 0.62f, 0.16f, 1f));
        tex.SetPixel(0, 1, new Color(0.12f, 0.08f, 0.3f, 1f));
        tex.Apply();
        bg.texture = tex;
        bg.raycastTarget = true;   // the whole page takes the taps
        var bgButton = bg.gameObject.AddComponent<Button>();
        bgButton.transition = Selectable.Transition.None;
        bgButton.onClick.AddListener(() => tapped = true);

        // Sun rays behind the Queen: thin bright bars turning slowly.
        rays = UIBuild.Rect(root.transform, "Rays", new Vector2(10f, 10f), new Vector2(0f, 330f));
        for (int i = 0; i < 12; i++)
        {
            var ray = UIBuild.Image(rays, "Ray", null, new Color(1f, 0.92f, 0.55f, 0.07f), new Vector2(60f, 1500f), Vector2.zero);
            ray.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i * 15f);
        }
        UIBuild.Image(root.transform, "Glow", circleSprite, new Color(1f, 0.85f, 0.4f, 0.35f), new Vector2(620f, 620f), new Vector2(0f, 330f));

        title = UIBuild.Rect(root.transform, "Title", new Vector2(1000f, 300f), new Vector2(0f, 760f));
        var congrats = UIBuild.Text(title, "Congrats", "CONGRATULATIONS!", titleFont, null, 84f, new Color(1f, 0.85f, 0.2f), new Vector2(1020f, 140f), new Vector2(0f, 50f));
        congrats.textWrappingMode = TextWrappingModes.NoWrap;
        congrats.enableAutoSizing = true;   // one line on any screen
        congrats.fontSizeMin = 40f;
        congrats.fontSizeMax = 84f;
        UIBuild.Text(title, "Sub", "You have beaten all the wasps!", font, outlinedText, 58f, Color.white, new Vector2(1000f, 90f), new Vector2(0f, -55f));

        // The Queen Bee, with the beaten Empress tipped over beside her.
        queen = UIBuild.Rect(root.transform, "Heroes", new Vector2(700f, 460f), new Vector2(0f, 330f));
        var wasp = UIBuild.Image(queen, "FallenEmpress", waspSprite, new Color(0.55f, 0.5f, 0.6f, 0.9f), new Vector2(210f, 210f), new Vector2(250f, -120f));
        wasp.preserveAspect = true;
        wasp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -150f);   // upside down: knocked out
        UIBuild.Text(queen, "Zzz", "x  x", font, outlinedText, 40f, new Color(1f, 0.5f, 0.5f), new Vector2(200f, 60f), new Vector2(250f, -40f));
        UIBuild.Image(queen, "Ring", circleSprite, new Color(1f, 1f, 1f, 0.95f), new Vector2(380f, 380f), new Vector2(-40f, 20f));
        UIBuild.Image(queen, "RingInner", circleSprite, new Color(0.73f, 0.6f, 1f), new Vector2(350f, 350f), new Vector2(-40f, 20f));
        var q = UIBuild.Image(queen, "Queen", queenSprite, Color.white, new Vector2(300f, 300f), new Vector2(-40f, 20f));
        q.preserveAspect = true;
        for (int i = 0; i < 3; i++)   // three stars above her head
        {
            var s = UIBuild.Image(queen, "Star", starSprite, Color.white, new Vector2(i == 1 ? 120f : 90f, i == 1 ? 120f : 90f), new Vector2(-40f + (i - 1) * 120f, 255f + (i == 1 ? 25f : 0f)));
            s.preserveAspect = true;
        }

        // Totals from the save.
        int stars = 0, won = 0, levels = GameCatalog.Instance.levels.Count;
        for (int i = 0; i < levels; i++) { stars += SaveSystem.GetStars(i); if (SaveSystem.GetStars(i) > 0) won++; }
        var stats = UIBuild.Rect(root.transform, "Stats", new Vector2(1000f, 170f), new Vector2(0f, 10f));
        Stat(stats, -320f, stars + " / " + levels * 3, "stars");
        Stat(stats, 0f, won + " / " + levels, "levels won");
        Stat(stats, 320f, PlayerStats.Honey.ToString(), "honey");

        // The Queen's speech bubble.
        var bubble = UIBuild.Image(root.transform, "Bubble", panelSprite, new Color(0.14f, 0.1f, 0.18f, 0.92f), new Vector2(980f, 300f), new Vector2(0f, -300f)).rectTransform;
        line = UIBuild.Text(bubble, "Line", "", font, null, 46f, Color.white, new Vector2(900f, 220f), new Vector2(0f, 10f));
        line.alignment = TextAlignmentOptions.Left;
        tapHint = UIBuild.Text(bubble, "Tap", "Tap to continue  >", font, null, 32f, new Color(1f, 0.85f, 0.3f), new Vector2(900f, 50f), new Vector2(0f, -118f));
        tapHint.alignment = TextAlignmentOptions.Right;
        UIBuild.Text(bubble, "Name", "QUEEN BEE", titleFont, null, 34f, new Color(1f, 0.85f, 0.3f), new Vector2(900f, 50f), new Vector2(0f, 125f)).alignment = TextAlignmentOptions.Left;

        buttons = UIBuild.Rect(root.transform, "Buttons", new Vector2(1000f, 160f), new Vector2(0f, -600f));
        UIBuild.Button(buttons, "Continue", panelSprite, new Color(0.3f, 0.75f, 0.25f), "Continue", font, outlinedText, new Vector2(440f, 140f), new Vector2(-235f, 0f), () => done = true);
        UIBuild.Button(buttons, "Menu", panelSprite, new Color(0.95f, 0.6f, 0.1f), "Main Menu", font, outlinedText, new Vector2(440f, 140f), new Vector2(235f, 0f), () => { toMenu = true; done = true; });
        buttons.gameObject.SetActive(false);

        confetti = UIBuild.Stretch(root.transform, "Confetti").gameObject.AddComponent<UIConfetti>();
        title.localScale = queen.localScale = Vector3.zero;
    }

    private void Stat(Transform parent, float x, string value, string label)
    {
        UIBuild.Image(parent, "StatBg", panelSprite, new Color(0f, 0f, 0f, 0.35f), new Vector2(300f, 160f), new Vector2(x, 0f));
        UIBuild.Text(parent, "Value", value, font, outlinedText, 60f, new Color(1f, 0.85f, 0.2f), new Vector2(300f, 80f), new Vector2(x, 22f));
        UIBuild.Text(parent, "Label", label, font, null, 34f, Color.white, new Vector2(300f, 50f), new Vector2(x, -45f));
    }
}
