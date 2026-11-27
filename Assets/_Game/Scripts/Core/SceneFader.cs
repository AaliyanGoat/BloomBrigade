using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// A black screen that fades in before a scene loads and fades out after, so menus and levels
// never cut hard. It builds its own little canvas the first time and survives scene loads.
public class SceneFader : MonoBehaviour
{
    private const float FadeTime = 0.25f;
    private static SceneFader instance;
    private CanvasGroup group;
    private bool busy;

    // Fade out, load the scene, fade back in.
    public static void Load(string sceneName)
    {
        if (instance == null) Create();
        if (!instance.busy) instance.StartCoroutine(instance.FadeAndLoad(sceneName));
    }

    // One full-screen black image on a canvas drawn above everything else.
    private static void Create()
    {
        var go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;
        instance = go.AddComponent<SceneFader>();
        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
        var image = new GameObject("Black").AddComponent<Image>();
        image.transform.SetParent(go.transform, false);
        image.color = Color.black;
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private IEnumerator FadeAndLoad(string sceneName)
    {
        busy = true;
        group.blocksRaycasts = true;                 // no double taps while fading
        yield return Fade(0f, 1f);
        yield return SceneManager.LoadSceneAsync(sceneName);
        yield return Fade(1f, 0f);
        group.blocksRaycasts = false;
        busy = false;
    }

    // Real time, so it works whatever timeScale is.
    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / FadeTime);
            yield return null;
        }
        group.alpha = to;
    }
}
