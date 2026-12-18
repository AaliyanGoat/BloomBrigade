using UnityEngine;
using UnityEngine.SceneManagement;

// Web build only: lets the web page move a save into the game, for example to carry progress
// from the PC version into the browser. The page calls
//   unityInstance.SendMessage("WebSaveBridge", "ImportSave", jsonText);
// and the game replaces its save, stores it and reopens the main menu.
// The object is made automatically when the web game starts; other builds never create it.
public class WebSaveBridge : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (Application.platform != RuntimePlatform.WebGLPlayer) return;
        var go = new GameObject("WebSaveBridge");
        go.AddComponent<WebSaveBridge>();
        DontDestroyOnLoad(go);
    }

    // Called from JavaScript with the whole save file as JSON text.
    public void ImportSave(string json)
    {
        if (!SaveSystem.Import(json)) { Debug.LogWarning("WebSaveBridge: that text is not a Bloom Brigade save."); return; }
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);   // the menu, so every screen shows the new progress
    }
}
