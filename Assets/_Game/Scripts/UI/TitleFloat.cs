using UnityEngine;

// Makes a title gently bob up and down and "breathe", so the menu feels alive.
public class TitleFloat : MonoBehaviour
{
    [SerializeField] private float height = 12f;     // pixels
    [SerializeField] private float speed = 1.6f;
    [SerializeField] private float breathe = 0.03f;  // +-3% size

    private RectTransform rect;
    private Vector2 home;

    private void Awake()
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
    }

    private void Update()
    {
        float s = Mathf.Sin(Time.unscaledTime * speed);
        rect.anchoredPosition = home + Vector2.up * s * height;
        float scale = 1f + Mathf.Sin(Time.unscaledTime * speed * 0.5f) * breathe;
        rect.localScale = new Vector3(scale, scale, 1f);
    }
}
