using UnityEngine;

// Obstacle from Level 4: every second bee that passes through is removed, so it halves the stream.
public class ThornGate : MonoBehaviour, IBeeZone
{
    [SerializeField] private int removeEvery = 2;   // 2 = every second bee

    private int count;

    // Count each bee once; remove every Nth one with a puff.
    // Bees have no physics: the crowd loop in BeeSpawner calls BeeEnter / BeeExit (see BeeZone).
    private Collider zoneShape;
    public Collider ZoneShape => zoneShape != null ? zoneShape : (zoneShape = BeeZones.FindShape(gameObject));
    private void OnEnable() => BeeZones.Register(this);
    private void OnDisable() => BeeZones.Unregister(this);
    public void BeeExit(Bee bee) { }

    public void BeeEnter(Bee bee)
    {
        if (bee.IsDead || bee.HasUsed(this)) return;
        bee.MarkUsed(this);
        count++;
        if (count % removeEvery != 0) return;
        FeedbackManager.Instance.BeeMeetsWasp(bee.transform.position);
        bee.Despawn();
    }

    // Restart: start counting again.
    public void ResetForNewRun()
    {
        count = 0;
    }
}
