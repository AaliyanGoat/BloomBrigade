using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Settings: music and sound volume sliders (saved), Graphics Auto / Lowest / Low / Medium / High (saved),
// and Reset progress with a second tap to confirm.
public class SettingsScreen : MonoBehaviour
{
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Button graphicsButton;
    [SerializeField] private TextMeshProUGUI graphicsLabel;
    [SerializeField] private Button vibrationButton;
    [SerializeField] private TextMeshProUGUI vibrationLabel;
    [SerializeField] private Button fpsButton;
    [SerializeField] private TextMeshProUGUI fpsLabel;
    [SerializeField] private Button resetButton;
    [SerializeField] private TextMeshProUGUI resetLabel;

    private bool confirmReset;

    private void Awake()
    {
        musicSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMusicVolume(v));
        sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetSfxVolume(v));
        if (graphicsButton != null) graphicsButton.onClick.AddListener(NextGraphics);
        if (vibrationButton != null) vibrationButton.onClick.AddListener(() =>
        {
            SaveSystem.Data.vibration = !SaveSystem.Data.vibration;
            SaveSystem.Save();
            Haptics.Medium();   // a buzz to show it is on
            ShowToggles();
        });
        // The FPS counter is for development builds; in the real game this button runs Auto-detect.
        if (fpsButton != null) fpsButton.onClick.AddListener(() =>
        {
            if (!Debug.isDebugBuild) { GraphicsBenchmark.Run(); return; }
            SaveSystem.Data.showFps = !SaveSystem.Data.showFps;
            SaveSystem.Save();
            FpsCounter.Refresh();
            ShowToggles();
        });
        resetButton.onClick.AddListener(OnResetPressed);
    }

    private void ShowToggles()
    {
        if (vibrationLabel != null) vibrationLabel.text = SaveSystem.Data.vibration ? "Vibration: On" : "Vibration: Off";
        if (fpsLabel != null) fpsLabel.text = !Debug.isDebugBuild ? "Auto-detect" : SaveSystem.Data.showFps ? "Show FPS: On" : "Show FPS: Off";
    }

    // Show the saved values without triggering a save.
    private void OnEnable()
    {
        musicSlider.SetValueWithoutNotify(SaveSystem.Data.musicVolume);
        sfxSlider.SetValueWithoutNotify(SaveSystem.Data.sfxVolume);
        ShowGraphics();
        ShowToggles();
        confirmReset = false;
        resetLabel.text = "Reset progress";
    }

    // Auto -> Lowest -> Low -> Medium -> High -> Auto. Choosing Auto runs the detection again (on PC it is High, in a browser Medium).
    private void NextGraphics()
    {
        if (GraphicsManager.Auto) { GraphicsManager.Set(GraphicsTier.Lowest, false); ShowGraphics(); return; }
        if (GraphicsManager.Tier < GraphicsTier.High) { GraphicsManager.Set(GraphicsManager.Tier + 1, false); ShowGraphics(); return; }
        if (GraphicsManager.IsPhoneApp) GraphicsBenchmark.Run();
        else { GraphicsManager.Set(GraphicsManager.AutoTier, true); ShowGraphics(); }
    }

    private void ShowGraphics()
    {
        if (graphicsLabel == null) return;
        graphicsLabel.enableAutoSizing = false;
        graphicsLabel.fontSize = 36f;
        string name = GraphicsManager.Auto ? "Auto (" + GraphicsManager.Tier + ")" : GraphicsManager.Tier.ToString();
        graphicsLabel.text = "Graphics: " + name + "\n<size=62%>" + GraphicsManager.Descriptions[(int)GraphicsManager.Tier] + "</size>";
    }

    // First tap asks; second tap really deletes progress (volumes and graphics are kept).
    private void OnResetPressed()
    {
        if (!confirmReset)
        {
            confirmReset = true;
            resetLabel.text = "Tap again to reset";
            return;
        }
        float music = SaveSystem.Data.musicVolume, sfx = SaveSystem.Data.sfxVolume;
        int tier = SaveSystem.Data.graphicsTier; bool auto = SaveSystem.Data.graphicsAuto, buzz = SaveSystem.Data.vibration, fps = SaveSystem.Data.showFps;
        SaveSystem.ResetAll();
        SaveSystem.Data.musicVolume = music;
        SaveSystem.Data.sfxVolume = sfx;
        SaveSystem.Data.graphicsTier = tier;
        SaveSystem.Data.graphicsAuto = auto;
        SaveSystem.Data.vibration = buzz;
        SaveSystem.Data.showFps = fps;
        SaveSystem.Save();
        confirmReset = false;
        resetLabel.text = "Progress reset";
    }
}
