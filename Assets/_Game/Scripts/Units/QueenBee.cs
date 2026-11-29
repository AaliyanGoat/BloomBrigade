using System.Collections.Generic;
using UnityEngine;

// The Queen Bee (booster). Her unique ability is RE-BLOOM: every flower she flies through instantly
// reopens with full petals, even a wilted one. She flies over rocks and thorns, knocks out every wasp
// in her path until her health is used up, and hits the nest hard if she reaches it.
[RequireComponent(typeof(Rigidbody))]
public class QueenBee : MonoBehaviour
{
    [SerializeField] private GameTuning tuning;
    [SerializeField] private TrailRenderer trail;
    [SerializeField] private float flyHeight = 1.1f;   // flies above the bees so she stands out
    [SerializeField] private Transform auraRing;       // flat glowing ring on the ground that shows the aura size
    [SerializeField] private float auraRadius = 3.5f;  // bees inside this circle become Royal (stronger, purple)
    [SerializeField] private float launchBurstRadius = 7f;   // for a moment after launch the aura is much wider
    [SerializeField] private float launchBurstTime = 0.6f;
    private float launchTime;

    // Read by every bee each physics step: is the aura on, and where is it?
    public static bool AuraActive { get; private set; }
    public static Vector3 AuraCenter { get; private set; }
    public static float AuraRadius { get; private set; }
    public static readonly Color AuraColor = new Color(0.85f, 0.45f, 1f);
    // Bee tint: above 1 so the yellow bee clearly turns bright purple (and glows a little with Bloom).
    public static readonly Color RoyalBeeTint = new Color(1.3f, 0.55f, 1.9f);

    // Statics can survive between Play sessions in the Editor: start with the aura off.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => AuraActive = false;

    private Rigidbody body;
    private int health;
    private readonly HashSet<FlowerGate> bloomed = new HashSet<FlowerGate>();

    public bool IsFlying { get; private set; }

    // The Queen starts switched off in the scene, so the Rigidbody is found the first time she is used.
    private Rigidbody Body => body != null ? body : body = GetComponent<Rigidbody>();

    // Leave the cannon with full health (base + Queen upgrade).
    public void Launch(Vector3 position)
    {
        var body = Body;
        health = PlayerStats.QueenHealth;
        bloomed.Clear();
        position.y = flyHeight;
        transform.position = position;
        body.position = position;
        gameObject.SetActive(true);
        if (trail != null) trail.Clear();
        body.linearVelocity = Vector3.forward * tuning.queenSpeed;
        IsFlying = true;
        AuraActive = true;
        launchTime = Time.time;
        AuraRadius = launchBurstRadius;
        AuraCenter = position;
        if (auraRing != null) auraRing.gameObject.SetActive(true);
        FeedbackManager.Instance.QueenLaunched(position);
    }

    // Past the end of the lane: done. While flying, keep the aura centre on her and pulse the ring.
    private void Update()
    {
        if (IsFlying)
        {
            AuraCenter = transform.position;
            // Launch burst: the aura starts wide and shrinks to its normal size, so the whole swarm near
            // the hive turns Royal at once.
            float burst = Mathf.Clamp01((Time.time - launchTime) / launchBurstTime);
            AuraRadius = Mathf.Lerp(launchBurstRadius, auraRadius, burst * burst);
            if (auraRing != null)
            {
                float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 6f);
                auraRing.localScale = Vector3.one * (AuraRadius * 2f * pulse);
                auraRing.position = new Vector3(transform.position.x, 0.05f, transform.position.z);   // on the ground
                auraRing.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
            }
        }
        if (IsFlying && transform.position.z > LaneProgress.BeeLimitZ(tuning.beeDespawnZ) + 8f) Retire();   // the Queen goes a bit further
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsFlying) return;

        if (other.TryGetComponent(out FlowerGate flower) && bloomed.Add(flower))
        {
            flower.Rebloom();   // the unique ability
            return;
        }

        if (other.TryGetComponent(out Wasp wasp) && !wasp.IsDead)
        {
            health -= wasp.Health;   // a tough wasp costs her more
            wasp.Knockout();
            if (health <= 0) Retire();
            return;
        }

        if (other.TryGetComponent(out BaseHealth nest) && nest.DamagedByBees)
        {
            nest.TakeDamage(PlayerStats.QueenNestDamage);
            Retire();
        }
        // Rocks and thorn gates are ignored: she flies over them.
    }

    // Stop and hide (used when she is spent, reaches the nest, leaves the lane, or on restart).
    public void Retire()
    {
        IsFlying = false;
        AuraActive = false;
        if (auraRing != null) auraRing.gameObject.SetActive(false);
        Body.linearVelocity = Vector3.zero;
        gameObject.SetActive(false);
    }
}
