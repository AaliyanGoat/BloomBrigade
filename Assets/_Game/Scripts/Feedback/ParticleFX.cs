using UnityEngine;

// The special-effect particle systems, each a single world-space system that we Emit() into at a point.
// One system per effect means no Instantiate/Destroy during play, no matter how many effects fire.
public class ParticleFX : MonoBehaviour
{
    [SerializeField] private ParticleSystem muzzlePuff;   // small glow at the cannon on each shot
    [SerializeField] private ParticleSystem killPop;      // spinning stars when a wasp dies
    [SerializeField] private ParticleSystem shockRing;    // expanding ring when the Queen knocks out a wasp
    [SerializeField] private ParticleSystem petalBurst;   // petals when a flower re-blooms or a Lucky Bloom appears
    [SerializeField] private ParticleSystem shards;       // little pieces when a knocked-out wasp shatters
    [SerializeField] private int shardCount = 12;
    [SerializeField] private int muzzleCount = 2;
    [SerializeField] private int killCount = 6;
    [SerializeField] private int petalCount = 18;

    public void Muzzle(Vector3 position) => Emit(muzzlePuff, position, muzzleCount);
    public void Kill(Vector3 position) => Emit(killPop, position, killCount);
    public void Shock(Vector3 position) => Emit(shockRing, position, 1);
    public void Shards(Vector3 position) => Emit(shards, position, shardCount);
    public void Petals(Vector3 position, Color color) => Emit(petalBurst, position + Vector3.up * 0.5f, petalCount, color);

    // Emit "count" particles at a world position, optionally tinted.
    private static void Emit(ParticleSystem system, Vector3 position, int count, Color? color = null)
    {
        if (system == null) return;
        var p = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
        if (color.HasValue) p.startColor = color.Value;
        system.Emit(p, count);
    }
}
