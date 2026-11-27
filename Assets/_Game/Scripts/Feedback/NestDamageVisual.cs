using UnityEngine;

// The wasp nest shrinks and leans as it loses health, so the player can see it is breaking.
public class NestDamageVisual : MonoBehaviour
{
    [SerializeField] private BaseHealth health;
    [SerializeField] private Transform model;            // the nest's visible model
    [SerializeField] private float minScale = 0.65f;     // size at 0 health
    [SerializeField] private float maxLean = 12f;        // degrees at 0 health
    [SerializeField] private float smoothing = 6f;

    private Vector3 fullScale;
    private float targetFraction = 1f;
    private float shownFraction = 1f;

    private void Awake() { fullScale = model.localScale; }
    private void OnEnable() { health.OnHealthChanged += HandleHealth; }
    private void OnDisable() { health.OnHealthChanged -= HandleHealth; }

    // A full reset (restart) snaps back at once; damage eases in.
    private void HandleHealth(int current, int max)
    {
        targetFraction = max > 0 ? (float)current / max : 1f;
        if (current == max) shownFraction = targetFraction;
    }

    private void Update()
    {
        shownFraction = Mathf.Lerp(shownFraction, targetFraction, smoothing * Time.deltaTime);
        float damage = 1f - shownFraction;
        model.localScale = fullScale * Mathf.Lerp(1f, minScale, damage);
        model.localRotation = Quaternion.Euler(0f, 0f, maxLean * damage);
    }
}
