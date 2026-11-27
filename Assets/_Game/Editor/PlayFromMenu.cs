using UnityEditor;
using UnityEditor.SceneManagement;

// Editor only: pressing Play always starts the game from the Menu scene, like the real build,
// even when the Game scene is the one open in the editor.
// Turn it off with Tools > Bloom Brigade > Play From Menu (to test the Game scene directly).
[InitializeOnLoad]
public static class PlayFromMenu
{
    private const string MenuPath = "Assets/_Game/Scenes/Menu.unity";
    private const string PrefKey = "BloomBrigade.PlayFromMenu";
    private const string MenuItem = "Tools/Bloom Brigade/Play From Menu";

    private static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);   // on by default
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    static PlayFromMenu() => Apply();

    // Tell Unity which scene Play should load first (null = the open scene).
    private static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath) : null;
    }

    [MenuItem(MenuItem)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuItem, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuItem, Enabled);
        return true;
    }
}
