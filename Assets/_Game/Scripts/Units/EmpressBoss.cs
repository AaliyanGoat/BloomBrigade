using UnityEngine;

// The Wasp Empress (Level 15 boss). Sits on a Wasp and adds the boss rules:
// - while she lives the nest is shielded (no bee can hurt it), so she must be beaten first;
// - every few seconds she summons a group of Guards around her;
// - at half health she raises her own shield: normal bees bounce off it, only the Queen Bee or a
//   Bomber Bee's blast can break it;
// - when she falls the nest shield drops, honey rains and time slows down.
[RequireComponent(typeof(Wasp))]
public class EmpressBoss : MonoBehaviour
{
    public static EmpressBoss Current { get; private set; }   // the boss bar and the nest read this

    [SerializeField] private GameObject shield;         // glowing bubble around her
    [SerializeField] private WaspData summon;           // what she calls in (Guards)
    [SerializeField] private float summonEvery = 6f;
    [SerializeField] private int summonCount = 4;
    [SerializeField] private int heavyHitDamage = 15;   // Queen or Bomber hit when she has no shield
    [SerializeField] private int defeatHoney = 100;

    private Wasp wasp;
    private float nextSummon;
    private bool shieldUsed;

    public bool Shielded => shield != null && shield.activeSelf;
    public int Health => wasp.Health;
    public int MaxHealth { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;

    private void Awake() { wasp = GetComponent<Wasp>(); }

    // Called by Wasp.Launch when she enters the lane.
    public void Begin(int health)
    {
        Current = this;
        MaxHealth = health;
        shieldUsed = false;
        if (shield != null) shield.SetActive(false);
        nextSummon = Time.time + 3f;
        FeedbackManager.Instance.EmpressArrives();
    }

    private void Update()
    {
        if (Current != this || wasp.IsDead) return;
        var game = GameManager.Instance;
        if (game.State != GameState.Playing) return;
        if (Time.time >= nextSummon)
        {
            nextSummon = Time.time + summonEvery;
            FindAnyObjectByType<WaspSpawner>().SpawnBurst(summon, summonCount, transform.position.z - 1.5f);
            FeedbackManager.Instance.EmpressSummons(transform.position);
        }
        if (shield != null && shield.activeSelf)
            shield.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 6f));
    }

    // After every normal hit: at half health the shield goes up (once).
    public void HealthChanged(int health)
    {
        if (!shieldUsed && health <= MaxHealth / 2)
        {
            shieldUsed = true;
            if (shield != null) shield.SetActive(true);
            FeedbackManager.Instance.EmpressShield(transform.position);
        }
    }

    // A Queen Bee or a Bomber blast: breaks the shield, or deals a heavy hit. Returns the damage to deal.
    public int HeavyHit()
    {
        if (Shielded)
        {
            shield.SetActive(false);
            FeedbackManager.Instance.EmpressShieldBroken(transform.position);
            return 0;
        }
        return heavyHitDamage;
    }

    // She was knocked out: the nest is open, honey and slow motion.
    public void Defeated()
    {
        if (Current != this) return;
        Current = null;
        if (shield != null) shield.SetActive(false);
        GameManager.Instance.UnlockNest();
        FindAnyObjectByType<HoneyCounter>().Add(defeatHoney);
        FeedbackManager.Instance.EmpressDefeated(transform.position, defeatHoney);
    }

    // She left the lane another way (reached the hive, or a restart): the nest must not stay locked.
    public void Gone()
    {
        if (Current == this) { Current = null; if (GameManager.Instance != null) GameManager.Instance.UnlockNest(); }
        if (shield != null) shield.SetActive(false);
    }
}
