using UnityEngine;

// Optional pickup: the first bee to touch it gives honey, once per run. The bee keeps flying.
public class HoneyDrop : MonoBehaviour, IBeeZone
{
    [SerializeField] private GameTuning tuning;
    [SerializeField] private GameObject visual;

    private HoneyCounter honeyCounter;
    private bool collected;

    // Called once by LevelLoader.
    public void Setup(HoneyCounter counter)
    {
        honeyCounter = counter;
    }

    // First bee only: pay honey, hide the drop, pop a number.
    // Bees have no physics: the crowd loop in BeeSpawner calls BeeEnter / BeeExit (see BeeZone).
    private Collider zoneShape;
    public Collider ZoneShape => zoneShape != null ? zoneShape : (zoneShape = BeeZones.FindShape(gameObject));
    private void OnEnable() => BeeZones.Register(this);
    private void OnDisable() => BeeZones.Unregister(this);
    public void BeeExit(Bee bee) { }

    public void BeeEnter(Bee bee)
    {
        if (collected || bee.IsDead) return;
        collected = true;
        visual.SetActive(false);
        honeyCounter.Add(tuning.honeyDropValue);
        FeedbackManager.Instance.HoneyCollected(transform.position, tuning.honeyDropValue);
    }

    // Restart: the drop comes back.
    public void ResetForNewRun()
    {
        collected = false;
        visual.SetActive(true);
    }
}
