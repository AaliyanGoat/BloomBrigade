using System.Collections.Generic;
using UnityEngine;

// "Lucky Bloom": a golden bonus flower with a big multiplier (x4, x5, x10) pops up on the lane for a few
// seconds, then vanishes. It never wilts. It comes more often when the lane is crowded with wasps,
// so the player gets help exactly when the game gets hard.
public class LuckyBloomSpawner : MonoBehaviour
{
    [SerializeField] private FlowerGate flowerPrefab;
    [SerializeField] private BeeSpawner beeSpawner;
    [SerializeField] private WaspSpawner waspSpawner;
    [SerializeField] private int[] multipliers = { 4, 5, 5, 10 };   // picked at random (5 is twice as likely)
    [SerializeField] private float firstDelay = 6f;
    [SerializeField] private float normalInterval = 14f;            // seconds between blooms...
    [SerializeField] private float busyInterval = 6f;               // ...or this, when the lane is crowded
    [SerializeField] private int busyWaspCount = 10;
    [SerializeField] private Vector2 lifetime = new Vector2(5f, 10f);
    [SerializeField] private float laneHalfWidth = 2.6f;
    [SerializeField] private Vector2 zRange = new Vector2(7f, 17f);  // close to the hive, easy to reach
    [SerializeField] private float minGap = 2.6f;                   // never closer than this to another flower
    [SerializeField] private float spinSpeed = 45f;                 // degrees per second
    [SerializeField] private int poolSize = 2;

    private readonly List<FlowerGate> pool = new List<FlowerGate>();
    private readonly Dictionary<FlowerGate, float> hideAt = new Dictionary<FlowerGate, float>();
    private float nextBloomTime;

    private void OnEnable() { waspSpawner.OnBigWave += BigWaveHelp; }
    private void OnDisable() { waspSpawner.OnBigWave -= BigWaveHelp; }

    // A big wave is coming: bloom up to bigWaveLuckyBlooms golden flowers at once.
    private void BigWaveHelp()
    {
        float now = GameManager.Instance.ElapsedTime;
        int count = waspSpawner.Tuning.bigWaveLuckyBlooms;
        foreach (FlowerGate f in pool)
        {
            if (count <= 0) break;
            if (f.gameObject.activeSelf) continue;
            Bloom(f, now, false);
            count--;
        }
    }

    // Make the few flowers we need once, switched off (no Instantiate during play).
    private void Awake()
    {
        for (int i = 0; i < poolSize; i++)
        {
            FlowerGate f = Instantiate(flowerPrefab, transform);
            f.gameObject.SetActive(false);
            pool.Add(f);
        }
    }

    private void Update()
    {
        if (GameManager.Instance.State != GameState.Playing) return;
        float now = GameManager.Instance.ElapsedTime;

        // Spin the active blooms, shrink them in their last half-second, remove them when time is up.
        foreach (FlowerGate f in pool)
        {
            if (!f.gameObject.activeSelf) continue;
            float left = hideAt[f] - now;
            if (left <= 0f || f.transform.position.z < LaneProgress.HiveZ) { Hide(f); continue; }   // March: the hive walked past it
            f.Spin(spinSpeed * Time.deltaTime);
            f.SetVisualScale(Mathf.Clamp01(left / 0.5f));
        }

        if (now < nextBloomTime) return;
        FlowerGate free = pool.Find(f => !f.gameObject.activeSelf);
        if (free != null) Bloom(free, now, true);
        bool busy = waspSpawner.ActiveCount >= busyWaspCount;
        nextBloomTime = now + (busy ? busyInterval : normalInterval);
    }

    // Place a golden flower with a random big multiplier at a random spot near the hive.
    private void Bloom(FlowerGate flower, float now, bool announce)
    {
        int value = multipliers[Random.Range(0, multipliers.Length)];
        var setup = new FlowerSetup { type = GateType.Multiply, value = value, petalsMax = 999, neverWilts = true };
        Vector3 position = FindFreeSpot();
        flower.transform.position = position;
        flower.transform.localScale = LaneDividers.PathsAt(position.z) >= 3 ? new Vector3(0.8f, 1f, 1f) : Vector3.one;   // fit a narrow path
        flower.gameObject.SetActive(true);
        flower.Setup(setup, beeSpawner);
        hideAt[flower] = now + Random.Range(lifetime.x, lifetime.y);
        flower.PopIn();
        FeedbackManager.Instance.LuckyBloom(position, value, announce);
    }

    // Try random spots until one is at least minGap away from every flower on the lane
    // (the level's flowers and other Lucky Blooms), so they never pile up on each other.
    private Vector3 FindFreeSpot()
    {
        FlowerGate[] flowers = FindObjectsByType<FlowerGate>(FindObjectsInactive.Exclude);
        Vector3 best = Vector3.zero;
        float bestGap = -1f;
        for (int attempt = 0; attempt < 20; attempt++)
        {
            Vector3 p = new Vector3(Random.Range(-laneHalfWidth, laneHalfWidth), 0f, Random.Range(zRange.x, zRange.y) + LaneProgress.Offset);
            p.x = LaneDividers.SnapToPathCenter(p.z, p.x);   // in a split lane, sit in the middle of a path
            float gap = float.MaxValue;
            foreach (FlowerGate f in flowers) gap = Mathf.Min(gap, DistanceToFlower(p, f));
            if (gap >= minGap) return p;
            if (gap > bestGap) { bestGap = gap; best = p; }   // keep the least crowded spot as a fallback
        }
        return best;
    }

    // Distance to a flower; for a sliding flower, the distance to the nearest point of its whole path.
    private static float DistanceToFlower(Vector3 p, FlowerGate f)
    {
        Vector3 c = f.transform.position;
        if (f.TryGetComponent(out SlideMover mover) && mover.Range > 0f)
        {
            c = mover.StartPosition;
            c.x = Mathf.Clamp(p.x, c.x - mover.Range, c.x + mover.Range);
        }
        return Vector3.Distance(p, c);
    }

    private void Hide(FlowerGate flower) => flower.gameObject.SetActive(false);

    // Restart: no blooms on the lane, first one after firstDelay.
    public void ResetForNewRun()
    {
        foreach (FlowerGate f in pool) Hide(f);
        nextBloomTime = firstDelay;
    }
}
