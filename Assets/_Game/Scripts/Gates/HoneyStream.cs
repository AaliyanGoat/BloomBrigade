using UnityEngine;

// A golden strip of honey on the lane. Bees zoom through it faster; wasps get stuck and slow down.
// It works for both sides at once, so placing your stream through it is a real choice.
public class HoneyStream : MonoBehaviour
{
    [SerializeField] private float beeMultiplier = 1.8f;    // bees inside go 1.8x faster
    [SerializeField] private float waspMultiplier = 0.5f;   // wasps inside go at half speed

    private void OnTriggerEnter(Collider other)
    {
        if (other.TryGetComponent(out Bee bee)) bee.SetSpeedMultiplier(beeMultiplier);
        else if (other.TryGetComponent(out Wasp wasp)) wasp.SetSpeedMultiplier(waspMultiplier);
    }

    // Leaving the honey: back to normal speed.
    private void OnTriggerExit(Collider other)
    {
        if (other.TryGetComponent(out Bee bee)) bee.SetSpeedMultiplier(1f);
        else if (other.TryGetComponent(out Wasp wasp)) wasp.SetSpeedMultiplier(1f);
    }

    // Called by LevelLoader: stretch the strip to the size given in the LevelData (X wide, Z long).
    public void Setup(Vector2 size)
    {
        transform.localScale = new Vector3(size.x, 1f, size.y);
    }
}
