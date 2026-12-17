using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Menu scene: Splash → Main Menu, and switching between Level Select, Shop and Settings.
// Only one screen is active at a time.
public class MenuController : MonoBehaviour
{
    [Header("Screens")]
    [SerializeField] private GameObject splash;
    [SerializeField] private GameObject mainMenu;
    [SerializeField] private GameObject levelSelect;
    [SerializeField] private GameObject shop;
    [SerializeField] private GameObject settings;
    [SerializeField] private GameObject missions;
    [SerializeField] private GameObject skins;

    [Header("Main menu buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button missionsButton;
    [SerializeField] private Button skinsButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private Button[] backButtons;   // every "Back" goes to the main menu

    [SerializeField] private float splashTime = 1.6f;

    [SerializeField] private float quitConfirmTime = 3f;

    private static bool splashShown;   // the splash plays once per launch, not on every return
    private float quitConfirmUntil;

    // Wire buttons and choose the first screen.
    private void Start()
    {
        playButton.onClick.AddListener(() => Show(levelSelect));
        shopButton.onClick.AddListener(() => Show(shop));
        settingsButton.onClick.AddListener(() => Show(settings));
        if (missionsButton != null) missionsButton.onClick.AddListener(() => Show(missions));
        if (skinsButton != null) skinsButton.onClick.AddListener(() => Show(skins));
        quitButton.onClick.AddListener(OnQuitPressed);
        if (Application.platform == RuntimePlatform.WebGLPlayer) quitButton.gameObject.SetActive(false);   // a web page cannot close itself
        foreach (Button back in backButtons) back.onClick.AddListener(() => Show(mainMenu));
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMenuMusic();   // menus have their own calmer track
            AudioManager.Instance.SetAmbience(true);
        }

        if (SceneLoader.OpenShopOnMenu)
        {
            SceneLoader.ClearShopRequest();
            Show(shop);
        }
        else if (!splashShown)
        {
            StartCoroutine(SplashThenMenu());
            // A phone's first launch: find the best graphics tier for it (about 10 seconds, once).
            if (GraphicsManager.IsPhoneApp && SaveSystem.Data.graphicsTier < 0 && !GraphicsBenchmark.Running) GraphicsBenchmark.Run();
        }
        else
        {
            Show(mainMenu);
        }
    }

    // Show the splash for splashTime seconds, then the main menu.
    private IEnumerator SplashThenMenu()
    {
        splashShown = true;
        Show(splash);
        yield return new WaitForSeconds(splashTime);
        Show(mainMenu);
    }

    // Quit asks once: the first tap changes the label, a second tap within quitConfirmTime quits.
    private void OnQuitPressed()
    {
        if (Time.unscaledTime < quitConfirmUntil)
        {
            Application.Quit();
            return;
        }
        quitConfirmUntil = Time.unscaledTime + quitConfirmTime;
        StartCoroutine(QuitLabel());
    }

    private IEnumerator QuitLabel()
    {
        var label = quitButton.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        string normal = label.text;
        label.text = "Tap again to quit";
        yield return new WaitForSecondsRealtime(quitConfirmTime);
        label.text = normal;
    }

    // Android Back button (Escape on PC): close the daily gift, go back from any screen to the
    // main menu, and on the main menu ask "Tap again to quit" (a second Back quits).
    private void Update()
    {
        if (!KeyboardInput.BackPressedThisFrame || current == splash) return;
        if (DailyGift.IsOpen) { DailyGift.CloseOpen(); return; }
        if (current != mainMenu) { Show(mainMenu); if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); return; }
        OnQuitPressed();
    }

    private GameObject current;

    // Turn on one screen and turn the others off.
    public void Show(GameObject screen)
    {
        current = screen;
        if (screen == mainMenu) DailyGift.TryShow(mainMenu.transform);   // once a day, on the main menu
        foreach (GameObject s in new[] { splash, mainMenu, levelSelect, shop, settings, missions, skins })
            if (s != null) s.SetActive(s == screen);
    }
}
