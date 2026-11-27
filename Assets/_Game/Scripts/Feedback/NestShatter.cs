using UnityEngine;

// When the nest is destroyed it breaks apart: the model disappears and chunks fly out with physics,
// then shrink away. Restart puts the nest back together. The chunks are made once (no Instantiate in play).
public class NestShatter : MonoBehaviour
{
    [SerializeField] private BaseHealth health;
    [SerializeField] private GameObject model;            // the whole nest model
    [SerializeField] private Rigidbody[] chunks;          // children, switched off until the break
    [SerializeField] private float force = 7f;
    [SerializeField] private float upForce = 5f;
    [SerializeField] private float spin = 8f;
    [SerializeField] private float lifetime = 2.5f;       // seconds before the chunks shrink away

    private Vector3[] homePositions;
    private Vector3[] homeScales;
    private float brokenAt = -1f;

    // Remember where every chunk belongs so restart can rebuild the nest.
    private void Awake()
    {
        homePositions = new Vector3[chunks.Length];
        homeScales = new Vector3[chunks.Length];
        for (int i = 0; i < chunks.Length; i++)
        {
            homePositions[i] = chunks[i].transform.localPosition;
            homeScales[i] = chunks[i].transform.localScale;
            chunks[i].gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        health.OnDestroyed += Break;
        health.OnHealthChanged += HandleHealth;
    }

    private void OnDisable()
    {
        health.OnDestroyed -= Break;
        health.OnHealthChanged -= HandleHealth;
    }

    // Hide the model and throw every chunk outwards and upwards with a random spin.
    private void Break()
    {
        model.SetActive(false);
        brokenAt = Time.time;
        Vector3 centre = transform.position;
        foreach (Rigidbody chunk in chunks)
        {
            chunk.gameObject.SetActive(true);
            Vector3 outward = (chunk.position - centre).normalized;
            chunk.linearVelocity = outward * force + Vector3.up * upForce * Random.Range(0.7f, 1.3f);
            chunk.angularVelocity = Random.insideUnitSphere * spin;
        }
    }

    // Chunks shrink to nothing near the end of their life.
    private void Update()
    {
        if (brokenAt < 0f) return;
        float age = Time.time - brokenAt;
        float shrink = Mathf.Clamp01((lifetime - age) / 0.5f);
        for (int i = 0; i < chunks.Length; i++) chunks[i].transform.localScale = homeScales[i] * shrink;
        if (age >= lifetime) brokenAt = -1f;
    }

    // Full health again (restart): rebuild the nest.
    private void HandleHealth(int current, int max)
    {
        if (current != max) return;
        model.SetActive(true);
        brokenAt = -1f;
        for (int i = 0; i < chunks.Length; i++)
        {
            chunks[i].linearVelocity = Vector3.zero;
            chunks[i].angularVelocity = Vector3.zero;
            chunks[i].transform.localPosition = homePositions[i];
            chunks[i].transform.localRotation = Quaternion.identity;
            chunks[i].transform.localScale = homeScales[i];
            chunks[i].gameObject.SetActive(false);
        }
    }
}
