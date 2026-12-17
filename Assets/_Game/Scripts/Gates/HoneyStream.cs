using UnityEngine;

// A golden strip of honey on the lane. Bees zoom through it faster; wasps get stuck and slow down.
// It works for both sides at once, so placing your stream through it is a real choice.
public class HoneyStream : MonoBehaviour, IBeeZone
{
    [SerializeField] private float beeMultiplier = 1.8f;    // bees inside go 1.8x faster
    [SerializeField] private float waspMultiplier = 0.5f;   // wasps inside go at half speed

    // Wasps still use physics triggers; bees come through the crowd loop (BeeEnter / BeeExit).
    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Wasp wasp)) wasp.SetSpeedMultiplier(waspMultiplier);
    }

    // Leaving the honey: back to normal speed.
    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out Wasp wasp)) wasp.SetSpeedMultiplier(1f);
    }

    private Collider zoneShape;
    public Collider ZoneShape => zoneShape != null ? zoneShape : (zoneShape = BeeZones.FindShape(gameObject));
    private void OnEnable() => BeeZones.Register(this);
    private void OnDisable() => BeeZones.Unregister(this);
    public void BeeEnter(Bee bee) => bee.SetSpeedMultiplier(beeMultiplier);
    public void BeeExit(Bee bee) => bee.SetSpeedMultiplier(1f);

    // Called by LevelLoader: stretch the strip to the size given in the LevelData (X wide, Z long).
    public void Setup(Vector2 size)
    {
        transform.localScale = new Vector3(size.x, 1f, size.y);
    }
}
