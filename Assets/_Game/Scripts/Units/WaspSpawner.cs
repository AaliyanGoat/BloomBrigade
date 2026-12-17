using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Card M4: spawns the waves listed in the LevelData near the nest, from one pool per wasp type.
// Difficulty: waves grow with the upgrades the player has bought, and ramp up during a level.
public class WaspSpawner : MonoBehaviour
{
    [SerializeField] private GameTuning tuning;
    [SerializeField] private Transform waspContainer;
    [SerializeField] private float spawnZ = 35f;
    [SerializeField] private float spawnY = 0.5f;
    [SerializeField] private float spawnHalfWidth = 3f;   // X random between -3 and 3
    [SerializeField] private int poolPrewarm = 20;
    [SerializeField] private float campWakeDistance = 16f;   // March camps charge when the hive is this close

    private readonly Dictionary<WaspData, ObjectPool<Wasp>> pools = new Dictionary<WaspData, ObjectPool<Wasp>>();
    private readonly List<Wasp> activeWasps = new List<Wasp>();
    private bool eliteAnnounced;   // the "Elite wasps!" warning shows once per run
    private float[] nextWaveTimes;   // when each wave in the level spawns next
    private List<WaveSetup> activeWaves;   // the level's waves, or stage 2's waves after the stage change
    private int rampStep;           // how many times the level has ramped up so far

    public GameTuning Tuning => tuning;
    public int ActiveCount => activeWasps.Count;   // Lucky Bloom comes more often when this is high
    public IReadOnlyList<Wasp> ActiveWasps => activeWasps;   // for the blob shadows

    private void Awake() => gameObject.AddComponent<WaspImpostors>().Init(this);   // Low / Lowest: wasps as picture copies
    public event Action<int> OnRamp;   // the HUD shows "The wasps grow stronger!"
    public event Action OnBigWave;     // banner + Lucky Blooms
    private float nextBigWave;

    // Spawn any wave whose time has come, and ramp up every rampInterval seconds. Only while Playing.
    private void Update()
    {
        GameManager game = GameManager.Instance;
        if (game.State != GameState.Playing || game.Level.march || game.StageTransition) return;   // March levels use fixed camps instead

        int step = Mathf.Min(tuning.rampMaxSteps, Mathf.FloorToInt(game.ElapsedTime / tuning.rampInterval));
        if (step > rampStep) { rampStep = step; OnRamp?.Invoke(rampStep); }

        if (game.ElapsedTime >= nextBigWave) SpawnBigWave(game);

        List<WaveSetup> waves = activeWaves;
        for (int i = 0; i < waves.Count; i++)
        {
            if (game.ElapsedTime < nextWaveTimes[i]) continue;
            int count = waves[i].wasp.health >= 100 ? waves[i].count : WaveSize(waves[i].count);   // a boss is never doubled
            for (int n = 0; n < count; n++) SpawnWasp(waves[i].wasp);
            nextWaveTimes[i] += waves[i].interval / (1f + game.Level.Difficulty);   // harder levels: waves come sooner
        }
    }

    // March levels: a camp of wasps in rows across the lane at Z, waiting until the hive is within campWakeDistance.
    public List<Wasp> SpawnCamp(CampSetup camp)
    {
        var campWasps = new List<Wasp>();
        int perRow = Mathf.Max(1, Mathf.CeilToInt(camp.width / 1.1f));
        int campCount = GameManager.Instance.Level.Harder(camp.count);   // harder levels: bigger camps
        for (int n = 0; n < campCount; n++)
        {
            Wasp wasp = GetPool(camp.wasp).Get();
            activeWasps.Add(wasp);
            float x = perRow == 1 ? 0f : Mathf.Lerp(-camp.width / 2f, camp.width / 2f, (n % perRow) / (float)(perRow - 1));
            float z = camp.z + (n / perRow) * 1.3f;
            wasp.Launch(new Vector3(x, spawnY, z), camp.wasp, this, SpeedMultiplier(), ExtraHealth());
            wasp.Hold(campWakeDistance);
            campWasps.Add(wasp);
        }
        return campWasps;
    }

    // A big wave: a wide line of the level's first wasp type all at once (the HUD and Lucky Bloom react to it).
    private void SpawnBigWave(GameManager game)
    {
        nextBigWave += tuning.bigWaveInterval;
        WaspData data = activeWaves[0].wasp;
        int count = game.Level.Harder(tuning.bigWaveBase + game.Level.levelNumber);
        for (int n = 0; n < count; n++)
        {
            Wasp wasp = GetPool(data).Get();
            activeWasps.Add(wasp);
            float x = LaneDividers.AwayFromWalls(Mathf.Lerp(-spawnHalfWidth, spawnHalfWidth, (n % 6) / 5f));
            float z = spawnZ + LaneProgress.Offset + (n / 6) * 1.5f;   // rows of six
            wasp.Launch(new Vector3(x, spawnY, z), data, this, SpeedMultiplier(), ExtraHealth());
        }
        FeedbackManager.Instance.BigWave();
        OnBigWave?.Invoke();
    }

    // Angry nest: a burst of wasps from right in front of the nest, in two rows across the lane.
    public void SpawnBurst(WaspData data, int count, float z)
    {
        for (int n = 0; n < count; n++)
        {
            Wasp wasp = GetPool(data).Get();
            activeWasps.Add(wasp);
            int perRow = Mathf.Max(1, Mathf.CeilToInt(count / 2f));
            float x = perRow == 1 ? 0f : Mathf.Lerp(-spawnHalfWidth, spawnHalfWidth, (n % perRow) / (float)(perRow - 1));
            x = LaneDividers.AwayFromWalls(x);
            wasp.Launch(new Vector3(x, spawnY, z + (n / perRow) * 1.2f), data, this, SpeedMultiplier(), ExtraHealth());
        }
    }

    // Base count, +extraWaspsPerUpgrade for every upgrade level bought, +rampExtraWasps per ramp step.
    private int WaveSize(int baseCount)
    {
        float upgradeFactor = 1f + tuning.extraWaspsPerUpgrade * PlayerStats.TotalUpgradeLevels;
        return Mathf.RoundToInt(baseCount * upgradeFactor) + rampStep * tuning.rampExtraWasps;
    }

    // Faster with upgrades and with each ramp step, but never above maxSpeedMultiplier.
    private float SpeedMultiplier()
    {
        float m = 1f + tuning.speedPerUpgrade * PlayerStats.TotalUpgradeLevels + tuning.rampSpeedStep * rampStep;
        float levelBonus = 1f + 0.5f * GameManager.Instance.Level.Difficulty;   // half the level bonus as extra speed
        return Mathf.Min(m, tuning.maxSpeedMultiplier) * levelBonus;
    }

    // +1 health for every upgradesPerExtraHealth upgrade levels the player owns.
    private int ExtraHealth() => PlayerStats.TotalUpgradeLevels / Mathf.Max(1, tuning.upgradesPerExtraHealth) + (HardMode.On ? HardMode.ExtraWaspHealth : 0);

    // Take a wasp of this type from its pool and send it down the lane at a random X.
    private void SpawnWasp(WaspData data)
    {
        Wasp wasp = GetPool(data).Get();
        activeWasps.Add(wasp);
        Vector3 position = new Vector3(LaneDividers.AwayFromWalls(UnityEngine.Random.Range(-spawnHalfWidth, spawnHalfWidth)), spawnY, spawnZ + LaneProgress.Offset);
        wasp.Launch(position, data, this, SpeedMultiplier(), ExtraHealth());
        if (data.displayName == "Elite" && !eliteAnnounced) { eliteAnnounced = true; FeedbackManager.Instance.EliteWasp(); }
    }

    // Finds the pool for a wasp type, creating (and prewarming) it the first time.
    private ObjectPool<Wasp> GetPool(WaspData data)
    {
        if (pools.TryGetValue(data, out ObjectPool<Wasp> pool)) return pool;

        pool = new ObjectPool<Wasp>(
            () => Instantiate(data.prefab, waspContainer),
            wasp => wasp.gameObject.SetActive(true),
            wasp => wasp.gameObject.SetActive(false),
            wasp => { if (wasp != null) Destroy(wasp.gameObject); },   // already gone when Play mode stops
            true, poolPrewarm);
        pools.Add(data, pool);

        var warm = new List<Wasp>();
        for (int i = 0; i < poolPrewarm; i++) warm.Add(pool.Get());
        foreach (Wasp wasp in warm) pool.Release(wasp);
        return pool;
    }

    // For bee steering: the closest live wasp ahead of "from", within "ahead" units forward and
    // "width" units to the side. Returns null if there is none.
    // Bomber Bee blast: knock out every live wasp within radius (on the ground plane). Returns how many.
    public int KnockoutAround(Vector3 center, float radius)
    {
        int count = 0;
        foreach (Wasp wasp in activeWasps.ToArray())   // a copy: Knockout removes wasps from the list
        {
            if (wasp.IsDead) continue;
            Vector3 d = wasp.transform.position - center; d.y = 0f;
            if (d.sqrMagnitude <= radius * radius) { wasp.Knockout(); count++; }
        }
        return count;
    }

    public Wasp FindTarget(Vector3 from, float ahead, float width)
    {
        Wasp best = null;
        float bestDz = float.MaxValue;
        foreach (Wasp wasp in activeWasps)
        {
            if (wasp.IsDead) continue;   // a wasp playing its knock-out animation is not a target
            Vector3 p = wasp.transform.position;
            float dz = p.z - from.z;
            if (dz < 0f || dz > ahead || Mathf.Abs(p.x - from.x) > width || dz >= bestDz) continue;
            best = wasp;
            bestDz = dz;
        }
        return best;
    }

    // Called by Wasp.Despawn: back into its own pool.
    public void Release(Wasp wasp)
    {
        activeWasps.Remove(wasp);
        pools[wasp.Data].Release(wasp);
    }

    // Restart: clear every wasp, reset the ramp and restart the wave timers.
    public void ResetForNewRun()
    {
        for (int i = activeWasps.Count - 1; i >= 0; i--)
            activeWasps[i].Despawn();

        rampStep = 0;
        eliteAnnounced = false;
        nextBigWave = tuning.bigWaveFirst;
        StartWaves(GameManager.Instance.Level.waves, 0f);
        foreach (WaveSetup w in GameManager.Instance.Level.stage2Waves) GetPool(w.wasp);   // prewarm stage 2 too
    }

    // Use these waves from now on, each starting firstDelay seconds after "now" (stage 2 uses this).
    public void StartWaves(List<WaveSetup> waves, float now)
    {
        activeWaves = waves;
        nextWaveTimes = new float[waves.Count];
        for (int i = 0; i < waves.Count; i++)
        {
            nextWaveTimes[i] = now + waves[i].firstDelay;
            GetPool(waves[i].wasp);   // prewarm now, not in the middle of play
        }
        if (now > 0f) nextBigWave = now + tuning.bigWaveFirst;
    }

    // Stage cleared: every wasp still on the lane is knocked out (with its effect).
    public void KnockoutAll()
    {
        foreach (Wasp wasp in activeWasps.ToArray()) if (!wasp.IsDead) wasp.Knockout();
    }
}
