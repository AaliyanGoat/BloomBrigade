using System;
using System.Reflection;
using UnityEditor;

// Editor only (not in the build): when Unity starts, set the Game view to Portrait 1080x1920
// so the phone layout is always visible. Unity has no public API for Game view sizes,
// so this uses reflection on Unity's internal GameViewSizes class.
[InitializeOnLoad]
public static class PortraitGameView
{
    private const int Width = 1080;
    private const int Height = 1920;
    private const string Label = "Portrait 1080x1920";
    private const string DoneKey = "BloomBrigade.PortraitSetThisSession";

    // Runs after every script reload; SessionState makes it act only once per Editor launch,
    // so you can still pick another size while working.
    static PortraitGameView()
    {
        if (SessionState.GetBool(DoneKey, false)) return;
        EditorApplication.delayCall += () =>
        {
            SessionState.SetBool(DoneKey, true);
            Apply();
        };
    }

    // Also available from the menu: Tools > Bloom Brigade > Portrait Game View.
    [MenuItem("Tools/Bloom Brigade/Portrait Game View")]
    public static void Apply()
    {
        try
        {
            Assembly editor = typeof(Editor).Assembly;
            Type sizesType = editor.GetType("UnityEditor.GameViewSizes");
            object sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
            object groupType = sizesType.GetProperty("currentGroupType").GetValue(sizes);
            object group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { groupType });
            Type g = group.GetType();

            int index = FindSize(group, g);
            if (index < 0)
            {
                Type sizeType = editor.GetType("UnityEditor.GameViewSize");
                Type kindType = editor.GetType("UnityEditor.GameViewSizeType");
                object size = Activator.CreateInstance(sizeType, Enum.ToObject(kindType, 1), Width, Height, Label); // 1 = FixedResolution
                g.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                index = (int)g.GetMethod("GetTotalCount").Invoke(group, null) - 1;
            }

            Type gameViewType = editor.GetType("UnityEditor.GameView");
            EditorWindow gameView = EditorWindow.GetWindow(gameViewType, false, null, false);
            BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo selected = gameViewType.GetProperty("selectedSizeIndex", flags);
            if (selected != null) selected.SetValue(gameView, index);
            else gameViewType.GetMethod("SizeSelectionCallback", flags).Invoke(gameView, new object[] { index, null });
            gameView.Repaint();
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning("Could not set the portrait Game view: " + e.Message);
        }
    }

    // Index of the 1080x1920 size in the current group, or -1 if it is not there yet.
    private static int FindSize(object group, Type g)
    {
        int count = (int)g.GetMethod("GetTotalCount").Invoke(group, null);
        for (int i = 0; i < count; i++)
        {
            object size = g.GetMethod("GetGameViewSize").Invoke(group, new object[] { i });
            Type s = size.GetType();
            if ((int)s.GetProperty("width").GetValue(size) == Width && (int)s.GetProperty("height").GetValue(size) == Height) return i;
        }
        return -1;
    }
}
