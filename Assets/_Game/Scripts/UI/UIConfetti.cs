using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Win confetti: small coloured petals that fall over the result screen and fade out.
// Made from plain UI Images, so it draws on top of the panel. Uses real time (slow-motion safe).
public class UIConfetti : MonoBehaviour
{
    [SerializeField] private int count = 45;
    [SerializeField] private float lifetime = 2.2f;
    [SerializeField] private Color[] colors =
    {
        new Color(1f, 0.85f, 0.2f), new Color(1f, 0.5f, 0.7f), new Color(1f, 1f, 1f),
        new Color(0.6f, 0.9f, 0.4f), new Color(1f, 0.6f, 0.2f)
    };

    private Image[] pieces;

    // Make the pieces once, hidden.
    private void Awake()
    {
        pieces = new Image[count];
        for (int i = 0; i < count; i++)
        {
            var image = new GameObject("Petal").AddComponent<Image>();
            image.transform.SetParent(transform, false);
            image.raycastTarget = false;          // never block the buttons
            image.rectTransform.sizeDelta = new Vector2(18f, 28f);
            image.gameObject.SetActive(false);
            pieces[i] = image;
        }
    }

    public void Burst()
    {
        StopAllCoroutines();
        StartCoroutine(Fall());
    }

    private IEnumerator Fall()
    {
        Rect area = ((RectTransform)transform).rect;
        int n = pieces.Length;
        var velocity = new Vector2[n];
        var spin = new float[n];
        for (int i = 0; i < n; i++)
        {
            Image p = pieces[i];
            p.gameObject.SetActive(true);
            p.color = colors[Random.Range(0, colors.Length)];
            // Start just above the top edge, spread across the width.
            p.rectTransform.anchoredPosition = new Vector2(Random.Range(area.xMin, area.xMax), area.yMax + Random.Range(0f, 300f));
            p.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            velocity[i] = new Vector2(Random.Range(-120f, 120f), Random.Range(-900f, -500f));
            spin[i] = Random.Range(-360f, 360f);
        }

        for (float t = 0f; t < lifetime; t += Time.unscaledDeltaTime)
        {
            float dt = Time.unscaledDeltaTime;
            float alpha = 1f - Mathf.Clamp01((t - lifetime * 0.6f) / (lifetime * 0.4f));   // fade over the last 40%
            for (int i = 0; i < n; i++)
            {
                RectTransform r = pieces[i].rectTransform;
                // Sideways wobble, like a falling petal.
                float wobble = Mathf.Sin((t + i) * 5f) * 150f;
                r.anchoredPosition += new Vector2(velocity[i].x + wobble, velocity[i].y) * dt;
                r.Rotate(0f, 0f, spin[i] * dt);
                Color c = pieces[i].color; c.a = alpha; pieces[i].color = c;
            }
            yield return null;
        }
        foreach (Image p in pieces) p.gameObject.SetActive(false);
    }
}
