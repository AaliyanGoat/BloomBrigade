using UnityEngine;

// Card M4: one wasp flies straight down the lane, takes hits from bees and damages the hive.
[RequireComponent(typeof(Rigidbody))]
public class Wasp : MonoBehaviour
{
    [SerializeField] private ScalePunch hitPunch;   // flinch when hit but not killed
    [SerializeField] private WaspHealthLabel healthLabel;   // "2", "3"... above tough wasps

    private Rigidbody body;
    private WaspSpawner spawner;
    private WaspData data;
    private int health;
    private bool isDead;
    private float flySpeed;   // speed after difficulty, before honey

    public WaspData Data => data;
    public int Health => health;
    public bool IsDead => isDead;

    [SerializeField] private float dieTime = 0.22f;   // knocked-out wasps pop, spin and shrink this long

    private Vector3 restScale;
    private Quaternion restRotation;

    // Cache the Rigidbody and the rest pose once.
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        restScale = transform.localScale;
        restRotation = transform.rotation;
    }

    // Called by WaspSpawner when the wasp leaves the pool. speedMultiplier and extraHealth come from
    // the difficulty system (stronger when the player has bought upgrades, and later in a level).
    public void Launch(Vector3 position, WaspData waspData, WaspSpawner owner, float speedMultiplier, int extraHealth)
    {
        data = waspData;
        spawner = owner;
        health = data.health + extraHealth;
        isDead = false;
        holding = false;
        transform.localScale = restScale;       // undo the knock-out animation of the last life
        transform.rotation = restRotation;
        if (healthLabel != null) healthLabel.Show(health);
        transform.position = position;
        body.position = position;
        flySpeed = data.speed * speedMultiplier;
        body.linearVelocity = Vector3.back * flySpeed;
    }

    // Honey streams slow wasps down while they are inside (1 = normal speed).
    public void SetSpeedMultiplier(float multiplier)
    {
        if (!isDead && !holding) body.linearVelocity = Vector3.back * flySpeed * multiplier;
    }

    // March camps: wait in place until the hive comes within wakeDistance, then charge.
    private bool holding;
    private float wakeDistance;

    public void Hold(float distance)
    {
        holding = true;
        wakeDistance = distance;
        body.linearVelocity = Vector3.zero;
    }

    // A bee touched this wasp. Returns false if the wasp was already dead, so that bee survives.
    public bool TakeHit()
    {
        if (isDead) return false;
        health--;
        if (health <= 0) { FeedbackManager.Instance.WaspKilled(transform.position); KnockedOut(); return true; }
        if (hitPunch != null) hitPunch.Punch();   // still alive: flinch so the player sees it took a hit
        if (healthLabel != null) healthLabel.Show(health);
        return true;
    }

    // The Queen Bee knocks a wasp out in one go.
    public void Knockout()
    {
        if (isDead) return;
        FeedbackManager.Instance.BeeMeetsWasp(transform.position);
        FeedbackManager.Instance.WaspKilled(transform.position);
        FeedbackManager.Instance.QueenShock(transform.position);
        KnockedOut();
    }

    // Knocked out: stop at once (so nothing else can hit it), play a short pop-spin-shrink,
    // then go back to the pool.
    private void KnockedOut()
    {
        if (isDead) return;
        isDead = true;
        body.linearVelocity = Vector3.zero;
        if (healthLabel != null) healthLabel.Show(0);
        StartCoroutine(DieAnimation());
    }

    private System.Collections.IEnumerator DieAnimation()
    {
        Vector3 start = transform.position;
        for (float t = 0f; t < dieTime; t += Time.deltaTime)
        {
            float p = t / dieTime;
            float size = p < 0.25f ? Mathf.Lerp(1f, 1.25f, p / 0.25f) : Mathf.Lerp(1.25f, 0f, (p - 0.25f) / 0.75f);
            transform.localScale = restScale * size;
            transform.Rotate(0f, 900f * Time.deltaTime, 0f, Space.World);
            transform.position = start + Vector3.up * (0.8f * p);
            yield return null;
        }
        spawner.Release(this);
    }

    // Reaching the hive hit zone damages the hive.
    private void OnTriggerEnter(Collider other)
    {
        if (isDead) return;
        if (other.TryGetComponent(out BaseHealth target) && !target.DamagedByBees)
        {
            target.TakeDamage(data.hiveDamage);
            Despawn();
        }
    }

    // Waiting camp wasps wake up when the hive is close. Safety: a wasp behind the hive is removed.
    private void Update()
    {
        if (isDead) return;
        if (holding && transform.position.z - LaneProgress.HiveZ < wakeDistance)
        {
            holding = false;
            body.linearVelocity = Vector3.back * flySpeed;
        }
        if (transform.position.z < spawner.Tuning.waspDespawnZ + LaneProgress.Offset)
            Despawn();
    }

    // Stop and go back to the pool (only once).
    public void Despawn()
    {
        if (isDead) return;
        isDead = true;
        body.linearVelocity = Vector3.zero;
        spawner.Release(this);
    }
}
