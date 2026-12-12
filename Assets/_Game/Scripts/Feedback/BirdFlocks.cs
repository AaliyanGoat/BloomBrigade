using UnityEngine;

// Daytime levels: every so often a small flock of birds flies across the sky above the trees in a
// loose V, flapping. The birds are simple dark silhouettes (a body and two flapping wings) made in
// code, and the same flock is reused every time.
public class BirdFlocks : MonoBehaviour
{
    [SerializeField] private int birds = 5;
    [SerializeField] private Vector2 everySeconds = new Vector2(12f, 22f);
    [SerializeField] private float speed = 7f;
    [SerializeField] private float height = 8f;
    [SerializeField] private float birdSize = 0.55f;

    private Transform flock;
    private Transform[] leftWings, rightWings;
    private bool active, flying;
    private float nextFlight, direction;

    public void Setup(bool daytime)
    {
        active = daytime;
        if (!active) { gameObject.SetActive(false); return; }
        var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));   // same shader as the aim guide, so it is always in the build
        mat.SetColor("_BaseColor", new Color(0.15f, 0.13f, 0.16f));
        flock = new GameObject("Flock").transform;
        flock.SetParent(transform, false);
        flock.localScale = Vector3.one * birdSize;
        leftWings = new Transform[birds]; rightWings = new Transform[birds];
        for (int i = 0; i < birds; i++)
        {
            var bird = new GameObject("Bird").transform;
            bird.SetParent(flock, false);
            int row = (i + 1) / 2; float side = i % 2 == 0 ? 1f : -1f;
            bird.localPosition = new Vector3(-row * 1.6f, Random.Range(-0.3f, 0.3f), side * row * 1.3f);   // V shape behind the leader
            Part(bird, mat, Vector3.zero, new Vector3(0.7f, 0.18f, 0.25f));
            leftWings[i] = Wing(bird, mat, -1f); rightWings[i] = Wing(bird, mat, 1f);
        }
        flock.gameObject.SetActive(false);
        nextFlight = Time.time + Random.Range(4f, 8f);
    }

    private static Transform Part(Transform parent, Material mat, Vector3 pos, Vector3 scale)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(c.GetComponent<Collider>());
        c.transform.SetParent(parent, false); c.transform.localPosition = pos; c.transform.localScale = scale;
        var r = c.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return c.transform;
    }

    private static Transform Wing(Transform bird, Material mat, float side)
    {
        var hinge = new GameObject("Wing").transform;
        hinge.SetParent(bird, false);
        Part(hinge, mat, new Vector3(0f, 0f, side * 0.45f), new Vector3(0.35f, 0.04f, 0.9f));
        return hinge;
    }

    private void Update()
    {
        if (!active || flock == null) return;
        if (!flying)
        {
            if (Time.time < nextFlight) return;
            // Start off one side of the view and fly across it.
            flying = true;
            direction = Random.value < 0.5f ? 1f : -1f;
            float z = Random.Range(12f, 30f) + LaneProgress.Offset;   // over the field, in the middle of the view
            flock.position = new Vector3(-30f * direction, height + Random.Range(-1f, 1f), z);
            flock.rotation = Quaternion.LookRotation(new Vector3(direction, 0f, Random.Range(-0.2f, 0.2f)));
            flock.gameObject.SetActive(true);
        }
        flock.position += flock.forward * speed * Time.deltaTime;
        float t = Time.time;
        for (int i = 0; i < leftWings.Length; i++)
        {
            float flap = Mathf.Sin(t * 9f + i * 0.7f) * 40f;
            leftWings[i].localRotation = Quaternion.Euler(flap, 0f, 0f);
            rightWings[i].localRotation = Quaternion.Euler(-flap, 0f, 0f);
        }
        if (Mathf.Abs(flock.position.x) > 32f && Mathf.Sign(flock.position.x) == direction)
        {
            flying = false;
            flock.gameObject.SetActive(false);
            nextFlight = Time.time + Random.Range(everySeconds.x, everySeconds.y);
        }
    }
}
