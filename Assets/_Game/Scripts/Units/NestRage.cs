using UnityEngine;

// The angry nest: when the nest falls to 50% health it sends out a swarm, and at 25% a bigger
// "last stand" swarm with one of the level's toughest wasps. This keeps the end of a level tense
// instead of easy. Each step happens once per run.
public class NestRage : MonoBehaviour
{
    [SerializeField] private BaseHealth nest;
    [SerializeField] private WaspSpawner spawner;
    [SerializeField] private float angryAt = 0.5f;
    [SerializeField] private float lastStandAt = 0.25f;
    [SerializeField] private float spawnAhead = 1.5f;   // wasps appear just in front of the nest

    private bool angryDone, lastStandDone;

    private void OnEnable() { nest.OnHealthChanged += HandleHealthChanged; }
    private void OnDisable() { nest.OnHealthChanged -= HandleHealthChanged; }

    private void HandleHealthChanged(int current, int max)
    {
        if (max <= 0) return;
        if (current >= max) { angryDone = false; lastStandDone = false; return; }   // a new run
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || current <= 0) return;

        float fraction = (float)current / max;
        if (!angryDone && fraction <= angryAt) { angryDone = true; Rage(false); }
        if (!lastStandDone && fraction <= lastStandAt) { lastStandDone = true; Rage(true); }
    }

    // Common wasps of this level, plus (last stand only) the toughest wasp type of the level.
    private void Rage(bool lastStand)
    {
        LevelData level = GameManager.Instance.Level;
        WaspData common = level.waves.Count > 0 ? level.waves[0].wasp : (level.camps.Count > 0 ? level.camps[0].wasp : null);
        if (common == null) return;

        float z = nest.transform.position.z - spawnAhead;
        int count = 4 + level.levelNumber / 2 + (lastStand ? 2 : 0);
        spawner.SpawnBurst(common, count, z);

        if (lastStand)
        {
            WaspData toughest = common;
            foreach (WaveSetup w in level.waves)
                if (w.wasp.health > toughest.health && w.wasp.health < 20) toughest = w.wasp;   // never a Giant
            foreach (CampSetup c in level.camps)
                if (c.wasp.health > toughest.health && c.wasp.health < 20) toughest = c.wasp;
            if (toughest != common) spawner.SpawnBurst(toughest, 1 + level.levelNumber / 4, z - 1.5f);
        }
        FeedbackManager.Instance.NestRage(nest.transform.position, lastStand);
    }
}
