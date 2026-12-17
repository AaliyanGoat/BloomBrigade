using TMPro;
using UnityEngine;

// Settings > Show FPS: a small frames-per-second readout in the bottom-left corner, on every screen.
// Shows the average over the last half second and the slowest frame in it.
// Built in code and kept across scenes, so no scene needs it.
public class FpsCounter : MonoBehaviour
{
    private static FpsCounter instance;
    private TextMeshProUGUI label;
    private int frames;
    private float time, worst;

    public static void Refresh()
    {
        bool on = SaveSystem.Data.showFps && Debug.isDebugBuild;   // development builds only
        if (on && instance == null) Create();
        if (instance != null) instance.gameObject.SetActive(on);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init() => Refresh();

    private static void Create()
    {
        var go = new GameObject("FpsCounter", typeof(Canvas));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        var text = new GameObject("Text", typeof(RectTransform));
        text.transform.SetParent(go.transform, false);
        var rt = (RectTransform)text.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;   // bottom-left corner, under the hive bar
        rt.sizeDelta = new Vector2(420f, 36f);
        instance = go.AddComponent<FpsCounter>();
        instance.label = text.AddComponent<TextMeshProUGUI>();
        instance.label.fontSize = 24f;
        instance.label.alignment = TextAlignmentOptions.BottomLeft;
        instance.label.fontStyle = FontStyles.Bold;
        instance.label.outlineWidth = 0.25f;
        instance.label.raycastTarget = false;
    }

    private void Update()
    {
        // Stay inside the safe area and scale with the screen (sized for a 1080-wide phone).
        float s = Mathf.Max(0.5f, Screen.height / 1920f);
        var rt = label.rectTransform;
        rt.localScale = Vector3.one * s;
        rt.anchoredPosition = new Vector2(Screen.safeArea.xMin + 12f * s, Screen.safeArea.yMin + 6f * s);

        float dt = Time.unscaledDeltaTime;
        frames++; time += dt; worst = Mathf.Max(worst, dt);
        if (time < 0.5f) return;
        float fps = frames / time;
        label.text = $"{fps:F0} FPS  <size=70%>(slowest {worst * 1000f:F0} ms)</size>";
        label.color = fps >= 50f ? new Color(0.5f, 1f, 0.5f) : fps >= 30f ? new Color(1f, 0.9f, 0.3f) : new Color(1f, 0.4f, 0.3f);
        frames = 0; time = 0f; worst = 0f;
    }
}
