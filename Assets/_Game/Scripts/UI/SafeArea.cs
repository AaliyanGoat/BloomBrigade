using System.Collections.Generic;
using UnityEngine;

// Keeps UI out of a phone's camera notch and the rounded corners / gesture bar.
// Put it on a full-screen panel: every direct child anchored to the top is moved down by the
// notch height, and every child anchored to the bottom is moved up by the gesture-bar height.
// Children that stretch over the whole screen (backgrounds, dimmers) are left alone.
// On a PC Screen.safeArea is the whole window, so nothing moves.
public class SafeArea : MonoBehaviour
{
    public static float DebugTopInset;   // pixels; set by a test to fake a notch in the Editor

    private readonly Dictionary<RectTransform, Vector2> original = new Dictionary<RectTransform, Vector2>();
    private readonly Dictionary<RectTransform, Vector4> originalOffsets = new Dictionary<RectTransform, Vector4>();
    private Rect lastArea;
    private Vector2Int lastSize;
    private float lastDebug = -1f;
    private Canvas canvas;

    private void OnEnable() { Apply(); }

    private void Update()
    {
        if (Screen.safeArea != lastArea || Screen.width != lastSize.x || Screen.height != lastSize.y || DebugTopInset != lastDebug) Apply();
    }

    private void Apply()
    {
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) return;
        lastArea = Screen.safeArea;
        lastSize = new Vector2Int(Screen.width, Screen.height);
        lastDebug = DebugTopInset;

        float scale = canvas.rootCanvas.scaleFactor > 0f ? canvas.rootCanvas.scaleFactor : 1f;
        float top = (Screen.height - lastArea.yMax + DebugTopInset) / scale;   // canvas units
        float bottom = lastArea.yMin / scale;

        foreach (RectTransform child in transform)
        {
            bool topAnchored = child.anchorMin.y > 0.99f;
            bool bottomAnchored = child.anchorMax.y < 0.01f;
            // A panel stretched between the top and bottom bars (like the world map) shrinks to stay between them.
            bool inset = child.anchorMin.y < 0.01f && child.anchorMax.y > 0.99f && (child.offsetMin.y != 0f || child.offsetMax.y != 0f || originalOffsets.ContainsKey(child));
            if (inset)
            {
                if (!originalOffsets.ContainsKey(child)) originalOffsets[child] = new Vector4(child.offsetMin.x, child.offsetMin.y, child.offsetMax.x, child.offsetMax.y);
                Vector4 o = originalOffsets[child];
                child.offsetMin = new Vector2(o.x, o.y + bottom);
                child.offsetMax = new Vector2(o.z, o.w - top);
                continue;
            }
            if (!topAnchored && !bottomAnchored) continue;
            if (!original.ContainsKey(child)) original[child] = child.anchoredPosition;
            Vector2 p = original[child];
            p.y += topAnchored ? -top : bottom;
            child.anchoredPosition = p;
        }
    }
}
