using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Graphics auto-detect: a ~10 second test behind a "Tuning graphics" screen. It plays Level 1 with
// a swarm of bees (nothing can win or lose, nothing is saved, missions don't count) and tries
// High, then Medium, then Low; the first that holds its frame-rate target is chosen. If none
// does, Lowest. Runs on a phone's first launch and from Settings > Graphics > Auto-detect.
public class GraphicsBenchmark : MonoBehaviour
{
    public static bool Running { get; private set; }

    private TextMeshProUGUI status;

    public static void Run()
    {
        if (Running) return;
        var go = new GameObject("GraphicsBenchmark");
        DontDestroyOnLoad(go);
        go.AddComponent<GraphicsBenchmark>();
    }

    private IEnumerator Start()
    {
        Running = true;
        float volume = AudioListener.volume;
        AudioListener.volume = 0f;
        BuildScreen();

        SceneLoader.LoadLevel(0);
        float wait = 0f;
        while ((GameManager.Instance == null || SceneManager.GetActiveScene().name != "Game") && wait < 15f) { wait += Time.unscaledDeltaTime; yield return null; }
        yield return new WaitForSecondsRealtime(1f);

        GraphicsTier pick = GraphicsTier.Lowest;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartForBenchmark();
            var bees = FindAnyObjectByType<BeeSpawner>();
            StartCoroutine(KeepSwarm(bees));
            yield return new WaitForSecondsRealtime(1f);

            GraphicsTier[] tries = { GraphicsTier.High, GraphicsTier.Medium, GraphicsTier.Low };
            int[] targets = { 60, 60, 30 };
            for (int i = 0; i < tries.Length; i++)
            {
                status.text = "Tuning graphics for your device...\n<size=70%>testing " + tries[i] + "</size>";
                GraphicsManager.Preview(tries[i]);
                yield return new WaitForSecondsRealtime(0.8f);   // settle
                int frames = 0; float time = 0f;
                while (time < 1.6f) { yield return null; time += Time.unscaledDeltaTime; frames++; }
                float fps = frames / time;
                // Low is locked to 30 FPS, so "holds its target" means close to it.
                if (fps >= targets[i] * 0.92f) { pick = tries[i]; break; }
            }
        }

        GraphicsManager.Set(pick, true);
        status.text = "Graphics: " + pick;
        yield return new WaitForSecondsRealtime(0.6f);
        Running = false;
        AudioListener.volume = volume;
        SceneLoader.LoadMenu();
        yield return new WaitForSecondsRealtime(1.2f);
        Destroy(gameObject);
    }

    // Keep about 120 bees in the air (they fly up and despawn at the shielded nest).
    private IEnumerator KeepSwarm(BeeSpawner bees)
    {
        while (Running && bees != null)
        {
            int missing = 120 - bees.ActiveCount;
            if (missing > 0) bees.SpawnBeesAt(new Vector3(0f, 0.5f, 3f), Mathf.Min(missing, 40), 2.5f);
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }

    // A plain screen in front of everything while the test runs.
    private void BuildScreen()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();   // blocks taps during the test
        // An invisible full-screen blocker (not drawn, so it does not skew the measurement) and a panel.
        var blocker = UIBuild.Stretch(transform, "Blocker").gameObject.AddComponent<Image>();
        blocker.color = new Color(0f, 0f, 0f, 0f);
        blocker.raycastTarget = true;
        blocker.canvasRenderer.cullTransparentMesh = true;
        var panel = UIBuild.Image(transform, "Panel", null, new Color(0.12f, 0.09f, 0.04f, 0.92f), new Vector2(1080f, 360f), Vector2.zero);
        status = UIBuild.Text(panel.transform, "Status", "Tuning graphics for your device...", null, null, 54f, new Color(1f, 0.85f, 0.3f), new Vector2(1000f, 300f), Vector2.zero);
    }
}
