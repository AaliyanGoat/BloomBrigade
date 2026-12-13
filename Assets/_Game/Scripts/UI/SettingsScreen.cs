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
    [SerializeField] private Button resetButton;
    [SerializeField] private TextMeshProUGUI resetLabel;

    private bool confirmReset;

    private void Awake()
    {
        musicSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetMusicVolume(v));
        sfxSlider.onValueChanged.AddListener(v => AudioManager.Instance?.SetSfxVolume(v));
        if (graphicsButton != null) graphicsButton.onClick.AddListener(() => { GraphicsQuality.Set(!GraphicsQuality.High); ShowGraphics(); });
        resetButton.onClick.AddListener(OnResetPressed);
    }

    // Show the saved values without triggering a save.
    private void OnEnable()
    {
        musicSlider.SetValueWithoutNotify(SaveSystem.Data.musicVolume);
        sfxSlider.SetValueWithoutNotify(SaveSystem.Data.sfxVolume);
        ShowGraphics();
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
        bool high = SaveSystem.Data.highGraphics;
        SaveSystem.ResetAll();
        SaveSystem.Data.musicVolume = music;
        SaveSystem.Data.sfxVolume = sfx;
        SaveSystem.Data.highGraphics = high;
        SaveSystem.Save();
        confirmReset = false;
        resetLabel.text = "Progress reset";
    }
}
