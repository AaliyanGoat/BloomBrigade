using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Level Select as a world map: a winding path from the morning meadow (Level 1, at the bottom) through
// the sunny fields and sunset woods up to the Wasp Empress's night castle (Level 15, at the top).
// The ground colour follows each level's time of day. Every level is a round stop on the path with its
// number and best stars; locked stops are grey. The player's hive sits on the next level to play, and
// the map scrolls there when it opens. Everything is built in code from the level list, so adding a
// level to the GameCatalog adds a stop to the map.
public class LevelSelectScreen : MonoBehaviour
{
    [Header("Map")]
    [SerializeField] private ScrollRect scroll;
    [SerializeField] private RectTransform content;      // inside the scroll view; height is set here
    [SerializeField] private float spacing = 250f;       // between stops
    [SerializeField] private float margin = 260f;        // above the last and below the first stop
    [SerializeField] private float wiggle = 250f;        // how far the path swings left and right

    [Header("Look")]
    [SerializeField] private Sprite circle;
    [SerializeField] private Sprite pillSprite;          // rounded 9-slice sprite for the region names
    [SerializeField] private Sprite star;
    [SerializeField] private Sprite hiveIcon;
    [SerializeField] private Sprite bossIcon;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Material outlinedText;
    [SerializeField] private TMP_FontAsset titleFont;

    private static readonly string[] Regions = { "Morning Meadow", "", "", "", "Royal Nest", "Sunny Fields", "", "", "Sunset Woods", "", "", "", "Firefly Night", "Mushroom Grove", "Empress's Castle" };

    private readonly List<Button> stops = new List<Button>();
    private readonly List<Image> stopFaces = new List<Image>();
    private RectTransform hive;
    private int nextLevel = -1;
    private bool built;

    private Button hardButton;
    private TextMeshProUGUI hardLabel;

    // Hard Mode switch next to Back, only once Level 15 has been beaten.
    private void ShowHardMode()
    {
        if (!HardMode.Unlocked) { if (hardButton != null) hardButton.gameObject.SetActive(false); return; }
        if (hardButton == null)
        {
            hardButton = UIBuild.Button(transform, "HardMode", pillSprite, Color.white, "", font, outlinedText,
                                        new Vector2(440f, 130f), new Vector2(240f, 150f), () => { HardMode.Set(!HardMode.On); ShowHardMode(); });
            var rt = (RectTransform)hardButton.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            hardLabel = hardButton.GetComponentInChildren<TextMeshProUGUI>();
            var back = transform.Find("Back") as RectTransform;
            if (back != null) back.anchoredPosition = new Vector2(-240f, back.anchoredPosition.y);
        }
        hardButton.gameObject.SetActive(true);
        hardButton.targetGraphic.color = HardMode.On ? new Color(0.85f, 0.18f, 0.15f) : new Color(0.45f, 0.4f, 0.55f);
        hardLabel.text = HardMode.On ? "Hard Mode: ON" : "Hard Mode: OFF";
    }

    private void OnEnable()
    {
        if (!built) Build();
        ShowHardMode();
        Refresh();
        Canvas.ForceUpdateCanvases();
        ScrollTo(nextLevel >= 0 ? nextLevel : SaveSystem.Data.unlockedLevel - 1);
    }

    // ---------- building the map (once) ----------
    private void Build()
    {
        built = true;
        var levels = GameCatalog.Instance.levels;
        int count = levels.Count;
        float height = margin * 2f + spacing * (count - 1);
        content.sizeDelta = new Vector2(content.sizeDelta.x, height);

        // Ground: a soft vertical gradient through every level's time of day.
        var ground = new GameObject("Ground", typeof(RectTransform), typeof(RawImage));
        ground.transform.SetParent(content, false);
        Stretch((RectTransform)ground.transform);
        var tex = new Texture2D(1, count, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int i = 0; i < count; i++) tex.SetPixel(0, i, GroundColor(levels[i]));
        tex.Apply();
        var raw = ground.GetComponent<RawImage>();
        raw.texture = tex; raw.raycastTarget = false;
        // Texture pixel i (centre at (i + 0.5) / count) lines up with stop i; the end colours carry on to the edges.
        float v0 = (0.5f - margin / spacing) / count;
        float v1 = (margin / spacing + count - 0.5f) / count;
        raw.uvRect = new Rect(0f, v0, 1f, v1 - v0);

        Decorate(levels, height);

        // Path dots between the stops, then the stops on top.
        for (int i = 0; i < count - 1; i++)
            for (int d = 1; d < 6; d++)
                Dot(Vector2.Lerp(StopPosition(i), StopPosition(i + 1), d / 6f));
        for (int i = 0; i < count; i++) BuildStop(i, levels[i]);

        // Region names where a new part of the world starts.
        for (int i = 0; i < count && i < Regions.Length; i++)
        {
            if (string.IsNullOrEmpty(Regions[i])) continue;
            // A dark pill halfway below the region's first stop, drawn over the path so the name stays clear.
            var pill = Img(content, "Region", pillSprite != null ? pillSprite : circle, new Color(0.1f, 0.06f, 0.03f, 0.7f), 0f);
            pill.type = Image.Type.Sliced; pill.raycastTarget = false;
            pill.rectTransform.sizeDelta = new Vector2(Regions[i].Length * 26f + 80f, 64f);
            pill.rectTransform.anchoredPosition = new Vector2(0f, StopPosition(i).y - spacing / 2f);
            var t = Text(pill.transform, "Name", Regions[i], 34f, titleFont, null);
            t.color = new Color(1f, 0.92f, 0.6f);
            t.rectTransform.sizeDelta = pill.rectTransform.sizeDelta;
            t.alignment = TextAlignmentOptions.Center;
        }

        // The hive marker: the player's hive, standing on the next level to play.
        hive = Img(content, "Hive", hiveIcon, Color.white, 120f).rectTransform;
        hive.GetComponent<Image>().preserveAspect = true;
    }

    private void BuildStop(int i, LevelData level)
    {
        bool boss = i == GameCatalog.Instance.levels.Count - 1;
        float size = boss ? 190f : 150f;
        var ring = Img(content, "Level" + (i + 1), circle, new Color(0.25f, 0.13f, 0.05f), size);
        ring.rectTransform.anchoredPosition = StopPosition(i);
        var button = ring.gameObject.AddComponent<Button>();
        int index = i;   // copy, so each lambda keeps its own number
        button.onClick.AddListener(() => SceneLoader.LoadLevel(index));
        var face = Img(ring.transform, "Face", circle, Color.white, size - 18f);
        face.raycastTarget = false;
        if (boss && bossIcon != null)
        {
            var icon = Img(face.transform, "Icon", bossIcon, Color.white, size * 0.75f);
            icon.preserveAspect = true; icon.raycastTarget = false;
        }
        else
        {
            var number = Text(face.transform, "Number", (i + 1).ToString(), 64f, font, outlinedText);
            number.alignment = TextAlignmentOptions.Center;
        }

        // Name beside the stop, on the open side of the path.
        var name = Text(ring.transform, "Name", level.levelName, 34f, font, outlinedText);
        float side = StopPosition(i).x <= 0f ? 1f : -1f;
        name.rectTransform.sizeDelta = new Vector2(380f, 60f);
        name.rectTransform.anchoredPosition = new Vector2(side * (size / 2f + 200f), 12f);
        name.alignment = side > 0f ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;

        // Three stars under the name.
        for (int s = 0; s < 3; s++)
        {
            var st = Img(ring.transform, "Star" + s, star, Color.white, 44f);
            float x = side * (size / 2f + 40f + s * 48f);
            if (side < 0f) x = side * (size / 2f + 40f + (2 - s) * 48f);
            st.rectTransform.anchoredPosition = new Vector2(x, -36f);
            st.raycastTarget = false;
        }
        stops.Add(button);
        stopFaces.Add(face);
    }

    // Small flowers by day and fireflies by night, scattered beside the path (same every time).
    private void Decorate(List<LevelData> levels, float height)
    {
        var random = new System.Random(15);
        Color[] petals = { new Color(1f, 0.6f, 0.8f), new Color(1f, 0.9f, 0.3f), Color.white, new Color(0.7f, 0.8f, 1f) };
        for (int n = 0; n < 140; n++)
        {
            float y = (float)random.NextDouble() * height;
            int level = Mathf.Clamp(Mathf.RoundToInt((y - margin) / spacing), 0, levels.Count - 1);
            float x = (float)(random.NextDouble() * 2.0 - 1.0) * 500f;
            if (Mathf.Abs(x - StopPosition(level).x) < 170f) continue;   // keep the path clear
            bool night = IsNight(levels[level]);
            Color c = night ? new Color(1f, 0.95f, 0.5f, 0.85f) : petals[random.Next(petals.Length)];
            float size = night ? 10f + (float)random.NextDouble() * 8f : 14f + (float)random.NextDouble() * 12f;
            var dot = Img(content, "Decor", circle, c, size);
            dot.rectTransform.anchoredPosition = new Vector2(x, y - height / 2f);
            dot.raycastTarget = false;
        }
    }

    // ---------- showing progress (every time the screen opens) ----------
    private void Refresh()
    {
        var levels = GameCatalog.Instance.levels;
        nextLevel = -1;
        for (int i = 0; i < stops.Count; i++)
        {
            bool unlocked = i < SaveSystem.Data.unlockedLevel && i < levels.Count;
            int stars = SaveSystem.GetStars(i);
            stops[i].interactable = unlocked;
            stopFaces[i].color = unlocked ? (stars > 0 ? new Color(1f, 0.86f, 0.35f) : Color.white) : new Color(0.55f, 0.55f, 0.55f);
            for (int s = 0; s < 3; s++)
                stops[i].transform.Find("Star" + s).GetComponent<Image>().color = s < stars ? Color.white : new Color(0.15f, 0.12f, 0.1f, 0.55f);
            stops[i].transform.Find("Name").GetComponent<TMP_Text>().text = unlocked ? levels[i].levelName : "Locked";
            if (unlocked && nextLevel < 0 && stars == 0) nextLevel = i;
        }
        int at = nextLevel >= 0 ? nextLevel : Mathf.Clamp(SaveSystem.Data.unlockedLevel - 1, 0, stops.Count - 1);
        hive.anchoredPosition = StopPosition(at) + new Vector2(0f, 120f);
        hive.SetAsLastSibling();
    }

    // The next stop pulses and the hive bobs over it.
    private void Update()
    {
        if (!built) return;
        float t = Time.unscaledTime;
        if (nextLevel >= 0)
        {
            float pulse = 1f + 0.08f * Mathf.Sin(t * 4f);
            stops[nextLevel].transform.localScale = new Vector3(pulse, pulse, 1f);
        }
        int at = nextLevel >= 0 ? nextLevel : Mathf.Clamp(SaveSystem.Data.unlockedLevel - 1, 0, stops.Count - 1);
        hive.anchoredPosition = StopPosition(at) + new Vector2(0f, 120f + 10f * Mathf.Sin(t * 3f));
    }

    private void ScrollTo(int index)
    {
        float viewport = scroll.viewport != null ? scroll.viewport.rect.height : ((RectTransform)scroll.transform).rect.height;
        float range = content.rect.height - viewport;
        if (range <= 0f) return;
        float y = margin + spacing * Mathf.Clamp(index, 0, stops.Count - 1);   // from the bottom
        scroll.verticalNormalizedPosition = Mathf.Clamp01((y - viewport / 2f) / range);
    }

    // ---------- helpers ----------
    private Vector2 StopPosition(int i)
    {
        float height = content.sizeDelta.y;
        return new Vector2(Mathf.Sin(i * 1.15f) * wiggle, margin + spacing * i - height / 2f);
    }

    private void Dot(Vector2 position)
    {
        var d = Img(content, "Path", circle, new Color(1f, 0.95f, 0.8f, 0.85f), 22f);
        d.rectTransform.anchoredPosition = position;
        d.raycastTarget = false;
    }

    private static bool IsNight(LevelData level) => level.night || (level.timeOfDay != null && level.timeOfDay.isNight);

    private static Color GroundColor(LevelData level)
    {
        if (level.levelNumber == 15) return new Color(0.24f, 0.12f, 0.32f);   // the Empress's castle
        string time = level.timeOfDay != null ? level.timeOfDay.name : "Noon";
        switch (time)
        {
            case "Morning": return new Color(0.5f, 0.76f, 0.42f);
            case "Sunset": return new Color(0.86f, 0.55f, 0.3f);
            case "Night": return new Color(0.14f, 0.18f, 0.36f);
            default: return new Color(0.34f, 0.68f, 0.32f);
        }
    }

    private Image Img(Transform parent, string name, Sprite sprite, Color color, float size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.sprite = sprite; image.color = color;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        return image;
    }

    private TextMeshProUGUI Text(Transform parent, string name, string text, float size, TMP_FontAsset typeface, Material material)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (typeface != null) t.font = typeface;
        if (material != null) t.fontSharedMaterial = material;
        t.text = text; t.fontSize = size; t.color = Color.white; t.raycastTarget = false;
        t.fontStyle = typeface == font ? FontStyles.Bold : FontStyles.Normal;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(size * 3f, size * 1.4f);
        return t;
    }

    private static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }
}
