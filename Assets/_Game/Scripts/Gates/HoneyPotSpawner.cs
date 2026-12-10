using UnityEngine;

// Honey pot levels: every few seconds a golden honey pot pops up somewhere on the lane, bobbing and
// glowing. Tap / click it before it fades and it bursts into extra bees right there, plus honey.
// The pots are a small fixed set reused all game (no Instantiate during play).
public class HoneyPotSpawner : MonoBehaviour
{
    [SerializeField] private Transform[] pots;           // made once in the scene, hidden until used
    [SerializeField] private BeeSpawner beeSpawner;
    [SerializeField] private HoneyCounter honey;
    [SerializeField] private Vector2 interval = new Vector2(4f, 7f);   // seconds between pots
    [SerializeField] private float lifetime = 3.5f;
    [SerializeField] private Vector2 zRange = new Vector2(8f, 22f);
    [SerializeField] private int beesPerPot = 5;
    [SerializeField] private int honeyPerPot = 5;
    [SerializeField] private float tapRadius = 110f;     // pixels (at 1080 px wide; scaled to the real screen)
    [SerializeField] private float potScale = 2.2f;      // pots must be easy to see and hit from the high camera

    private bool active;
    private float nextPot;
    private readonly float[] bornAt = new float[8];
    private Vector3[] homes = new Vector3[8];

    public void Setup(LevelData level)
    {
        active = level.honeyPots;
        ResetForNewRun();
    }

    public void ResetForNewRun()
    {
        nextPot = 3f;
        foreach (Transform p in pots) p.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!active) return;
        var game = GameManager.Instance;
        if (game.State != GameState.Playing || game.StageTransition) return;

        // A new pot appears in a free slot.
        if (game.ElapsedTime >= nextPot)
        {
            nextPot = game.ElapsedTime + Random.Range(interval.x, interval.y);
            for (int i = 0; i < pots.Length; i++)
            {
                if (pots[i].gameObject.activeSelf) continue;
                homes[i] = new Vector3(Random.Range(-3f, 3f), 0.9f, Random.Range(zRange.x, zRange.y) + LaneProgress.Offset);
                homes[i].x = LaneDividers.SnapToPathCenter(homes[i].z, homes[i].x);
                pots[i].position = homes[i];
                pots[i].gameObject.SetActive(true);
                bornAt[i] = Time.time;
                FeedbackManager.Instance.HoneyPotAppears(homes[i]);
                break;
            }
        }

        Camera cam = Camera.main;
        bool tapped = PointerInput.PressedThisFrame;
        for (int i = 0; i < pots.Length; i++)
        {
            if (!pots[i].gameObject.activeSelf) continue;
            float age = Time.time - bornAt[i];
            if (age > lifetime) { pots[i].gameObject.SetActive(false); continue; }

            // Pop in, bob and spin; blink in the last second as a warning.
            float pop = Mathf.Clamp01(age / 0.25f);
            float size = pop < 1f ? Mathf.Sin(pop * Mathf.PI * 0.5f) * 1.2f : 1f + 0.06f * Mathf.Sin(age * 6f);
            bool blinkOff = age > lifetime - 1f && Mathf.Repeat(age * 8f, 1f) > 0.6f;
            pots[i].localScale = Vector3.one * (blinkOff ? 0f : size * potScale);
            pots[i].position = homes[i] + Vector3.up * (0.15f * Mathf.Sin(age * 4f));
            pots[i].Rotate(0f, 90f * Time.deltaTime, 0f);

            // Tapped close enough on screen?
            if (tapped && cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(pots[i].position);
                float radius = tapRadius * Screen.width / 1080f;
                if (sp.z > 0f && Vector2.Distance(sp, PointerInput.ScreenPosition) <= radius)
                {
                    pots[i].gameObject.SetActive(false);
                    beeSpawner.SpawnBeesAt(pots[i].position, beesPerPot);
                    honey.Add(honeyPerPot);
                    FeedbackManager.Instance.HoneyPotBurst(pots[i].position, beesPerPot);
                    tapped = false;   // one pot per tap
                }
            }
        }
    }
}
