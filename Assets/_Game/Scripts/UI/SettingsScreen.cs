using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Settings: music and sound volume sliders (saved), Graphics High / Low (saved),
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
        if (graphicsButton != null) graphicsButton.onClick.AddListener(() => { GraphicsQuality.Set(!GraphicsQuality.High); ShowGraphics(); });
        if (vibrationButton != null) vibrationButton.onClick.AddListener(() =>
        {
            SaveSystem.Data.vibration = !SaveSystem.Data.vibration;
            SaveSystem.Save();
            Haptics.Medium();   // a buzz to show it is on
            ShowToggles();
        });
        if (fpsButton != null) fpsButton.onClick.AddListener(() =>
        {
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
        if (fpsLabel != null) fpsLabel.text = SaveSystem.Data.showFps ? "Show FPS: On" : "Show FPS: Off";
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

    private void ShowGraphics()
    {
        if (graphicsLabel != null) graphicsLabel.text = GraphicsQuality.High ? "Graphics: High" : "Graphics: Low (faster)";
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
        bool chosen = SaveSystem.Data.graphicsChosen, high = SaveSystem.Data.highGraphics, buzz = SaveSystem.Data.vibration, fps = SaveSystem.Data.showFps;
        SaveSystem.ResetAll();
        SaveSystem.Data.musicVolume = music;
        SaveSystem.Data.sfxVolume = sfx;
        SaveSystem.Data.highGraphics = high;
        SaveSystem.Data.graphicsChosen = chosen;
        SaveSystem.Data.vibration = buzz;
        SaveSystem.Data.showFps = fps;
        SaveSystem.Save();
        confirmReset = false;
        resetLabel.text = "Progress reset";
    }
}
