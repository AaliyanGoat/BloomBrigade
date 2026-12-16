using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Small helpers for screens that are built in code (daily gift, victory page).
public static class UIBuild
{
    public static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;   // UI
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return rt;
    }

    // Fill the whole parent.
    public static RectTransform Stretch(Transform parent, string name)
    {
        var rt = Rect(parent, name, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        return rt;
    }

    public static Image Image(Transform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 position)
    {
        var img = Rect(parent, name, size, position).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sprite != null && sprite.border.sqrMagnitude > 0f ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, TMP_FontAsset font, Material material,
                                       float size, Color color, Vector2 box, Vector2 position)
    {
        var t = Rect(parent, name, box, position).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        if (material != null) t.fontSharedMaterial = material;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }

    public static Button Button(Transform parent, string name, Sprite sprite, Color color, string label, TMP_FontAsset font,
                                Material material, Vector2 size, Vector2 position, UnityEngine.Events.UnityAction onClick)
    {
        var img = Image(parent, name, sprite, color, size, position);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(onClick);
        b.onClick.AddListener(() => { if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); });
        img.gameObject.AddComponent<UIButtonFX>();
        var text = Text(img.transform, "Label", label, font, material, size.y * 0.42f, Color.white, size - new Vector2(40f, 20f), Vector2.zero);
        text.enableAutoSizing = true;   // long labels shrink to fit instead of spilling out
        text.fontSizeMin = 20f;
        text.fontSizeMax = size.y * 0.42f;
        return b;
    }
}
