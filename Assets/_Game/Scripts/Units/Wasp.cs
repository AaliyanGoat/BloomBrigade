using UnityEngine;

// Card M4: one wasp flies straight down the lane, takes hits from bees and damages the hive.
[RequireComponent(typeof(Rigidbody))]
public class Wasp : MonoBehaviour
{
    [SerializeField] private ScalePunch hitPunch;   // flinch when hit but not killed
    [SerializeField] private WaspHealthLabel healthLabel;   // "2", "3"... above tough wasps

    private Rigidbody body;
    public Collider Shape { get; private set; }
    public bool IsBoss => boss != null;

    // Low / Lowest tiers: WaspImpostors draws this wasp as a picture copy, so its body parts stop drawing.
    private bool drawnAsCopy;
    public void SetDrawnAsCopy(bool on)
    {
        if (drawnAsCopy == on || bodyRenderers == null) return;
        drawnAsCopy = on;
        foreach (Renderer r in bodyRenderers) r.forceRenderingOff = on;
    }
    private WaspSpawner spawner;
    private WaspData data;
    private int health;
    private bool isDead;
    private float flySpeed;   // speed after difficulty, before honey

    public WaspData Data => data;
    public int Health => health;
    public bool IsDead => isDead;

    [SerializeField] private float dieTime = 0.6f;    // the knock-out: fly at the screen, crack, shatter

    private Vector3 restScale;
    private Quaternion restRotation;
    private Renderer[] bodyRenderers;      // flashed white, then glowing red, while it dies
    private MaterialPropertyBlock flash;
    private Transform cracks;              // glowing crack quad shown just before the shatter
    private EmpressBoss boss;              // only the Wasp Empress has this

    // Cache the Rigidbody and the rest pose once.
    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        Shape = GetComponent<Collider>() ?? GetComponentInChildren<Collider>();   // bees test against this shape
        boss = GetComponent<EmpressBoss>();
        restScale = transform.localScale;
        restRotation = transform.rotation;
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true)) if (r is MeshRenderer && r.GetComponent<TMPro.TextMeshPro>() == null) list.Add(r);
        bodyRenderers = list.ToArray();
        flash = new MaterialPropertyBlock();
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);   // made once per pooled wasp
        Destroy(quad.GetComponent<Collider>());
        quad.name = "Cracks";
        quad.transform.SetParent(transform, false);
        quad.transform.localPosition = Vector3.up * 0.5f;
        var qr = quad.GetComponent<MeshRenderer>();
        qr.sharedMaterial = WaspCracks.Material;
        qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        cracks = quad.transform;
        cracks.gameObject.SetActive(false);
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
        foreach (Renderer r in bodyRenderers) r.SetPropertyBlock(null);
        cracks.gameObject.SetActive(false);
        if (healthLabel != null) healthLabel.Show(health);
        transform.position = position;
        body.position = position;
        flySpeed = data.speed * speedMultiplier;
        body.linearVelocity = Vector3.back * flySpeed;
        if (boss != null) boss.Begin(health);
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
        if (boss != null && boss.Shielded) { FeedbackManager.Instance.ShieldBlock(transform.position); return true; }   // the bee is spent, no damage
        health--;
        if (boss != null && health > 0) boss.HealthChanged(health);
        if (health <= 0)
        {
            FeedbackManager.Instance.WaspKilled(transform.position);
            if (data.health >= 3) FeedbackManager.Instance.ToughKill(transform.position);   // Soldier, Elite, Giant: real slow motion
            if (boss != null) boss.Defeated();
            KnockedOut();
            return true;
        }
        if (hitPunch != null) hitPunch.Punch();   // still alive: flinch so the player sees it took a hit
        if (healthLabel != null) healthLabel.Show(health);
        return true;
    }

    // The Queen Bee knocks a wasp out in one go.
    public void Knockout()
    {
        if (isDead) return;
        if (boss != null)
        {
            // The Empress is not knocked out in one go: the Queen or a Bomber breaks her shield or hits hard.
            int damage = boss.HeavyHit();
            FeedbackManager.Instance.QueenShock(transform.position);
            if (damage <= 0) return;
            health -= damage;
            if (healthLabel != null) healthLabel.Show(health);
            if (hitPunch != null) hitPunch.Punch();
            if (health > 0) { boss.HealthChanged(health); return; }
            FeedbackManager.Instance.WaspKilled(transform.position);
            FeedbackManager.Instance.ToughKill(transform.position);
            boss.Defeated();
            KnockedOut();
            return;
        }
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

    // The knock-out, played in its own slow motion while the game runs on:
    // 1) it flashes white and is flung up toward the camera, growing;
    // 2) it hangs there spinning slowly, glowing red, while bright cracks spread over it;
    // 3) it shatters into pieces and is gone.
    private System.Collections.IEnumerator DieAnimation()
    {
        Vector3 start = transform.position;
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 toward = cam != null ? (cam.position - start).normalized : Vector3.up;
        Vector3 flungTo = start + toward * 6f;   // well toward the screen, so it looms large
        bool shattered = false;
        for (float t = 0f; t < dieTime; t += Time.deltaTime)
        {
            float p = t / dieTime;
            if (p < 0.3f)
            {
                float e = 1f - Mathf.Pow(1f - p / 0.3f, 3f);   // fast, then easing
                transform.position = Vector3.Lerp(start, flungTo, e);
                transform.localScale = restScale * Mathf.Lerp(1f, 1.7f, e);
                Tint(Color.Lerp(new Color(2f, 2f, 2f), new Color(1.4f, 0.45f, 0.2f), e));
            }
            else if (p < 0.8f)
            {
                float c = (p - 0.3f) / 0.5f;
                transform.position = flungTo + Random.insideUnitSphere * 0.04f * c;   // trembling as it cracks
                transform.Rotate(0f, 140f * Time.deltaTime, 0f, Space.World);
                if (!cracks.gameObject.activeSelf) cracks.gameObject.SetActive(true);
                if (cam != null) cracks.rotation = Quaternion.LookRotation(cracks.position - cam.position);
                cracks.localScale = Vector3.one * Mathf.Lerp(0.8f, 2.6f, c);
                Tint(Color.Lerp(new Color(1.4f, 0.45f, 0.2f), new Color(2f, 0.9f, 0.4f), c));
            }
            else
            {
                if (!shattered) { shattered = true; FeedbackManager.Instance.WaspShatter(transform.position); cracks.gameObject.SetActive(false); }
                transform.localScale = restScale * Mathf.Lerp(1.7f, 0f, (p - 0.8f) / 0.2f);
            }
            yield return null;
        }
        if (!shattered) FeedbackManager.Instance.WaspShatter(transform.position);
        foreach (Renderer r in bodyRenderers) r.SetPropertyBlock(null);
        cracks.gameObject.SetActive(false);
        spawner.Release(this);
    }

    private void Tint(Color c)
    {
        foreach (Renderer r in bodyRenderers)
        {
            r.GetPropertyBlock(flash);
            flash.SetColor("_BaseColor", c);
            r.SetPropertyBlock(flash);
        }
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
        if (boss != null) boss.Gone();
        if (isDead) return;
        isDead = true;
        body.linearVelocity = Vector3.zero;
        spawner.Release(this);
    }
}
