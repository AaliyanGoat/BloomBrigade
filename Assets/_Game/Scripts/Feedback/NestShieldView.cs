using UnityEngine;

// Shows a glowing bubble around the nest while it cannot be damaged (Level 15, until the Empress falls).
public class NestShieldView : MonoBehaviour
{
    [SerializeField] private BaseHealth nest;
    [SerializeField] private Transform bubble;

    private Vector3 size;

    private void Awake() { size = bubble.localScale; }

    private void Update()
    {
        bool on = nest.Invulnerable;
        if (bubble.gameObject.activeSelf != on) bubble.gameObject.SetActive(on);
        if (on) bubble.localScale = size * (1f + 0.04f * Mathf.Sin(Time.time * 5f));
    }
}
