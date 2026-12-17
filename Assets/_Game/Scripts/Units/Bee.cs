using System.Collections.Generic;
using UnityEngine;

// One bee: flies up the lane, drifting a little toward the nearest wasp ahead, and handles what it
// touches (wasps, the nest, rocks). Flowers, thorns, honey streams and logs handle bees themselves.
// Crowd system: a bee has no Rigidbody, no collider and no Update of its own. BeeSpawner moves every
// bee in one loop (Step) and checks what each one touches with simple shape tests (no physics engine),
// which is what makes hundreds of bees cheap. The behaviour is the same as the old physics version.
public class Bee : MonoBehaviour
{
    [SerializeField] private TrailRenderer trail;   // only special bees leave a coloured trail
    private BeeSpawner spawner;
    private float baseRadius;                      // touch radius at normal size (from the prefab's old collider)
    private Vector3 touchCentre;                   // local offset of that sphere
    public float Radius => baseRadius * (transform.localScale.x / normalScale.x);
    public Vector3 TouchPoint => transform.TransformPoint(touchCentre);
    public readonly List<Object> contacts = new List<Object>();   // what it is touching now (for enter / exit)
    private readonly HashSet<Component> usedGates = new HashSet<Component>();   // flowers, thorns, logs already passed
    private int obstacleLayer;
    private Wasp target;
    private float nextTargetTime;
    private float speedMultiplier = 1f;   // 1.8 inside a honey stream
    private float pushX;                  // sideways kick from a bounce mushroom, fades out
    private int hitsLeft = 1;             // Armored Bees take 3 wasp hits
    private Renderer[] renderers;
    private Vector3 normalScale;
    public float SizeScale => transform.localScale.x / normalScale.x;   // 1 = normal, bigger for special bees
    public int LookIndex => IsRoyal ? 3 : Kind == BeeKind.Armored ? 1 : Kind == BeeKind.Bomber ? 2 : 0;
    public WingFlap Wings => wings;
    private Renderer[] skinParts;        // body and head: the parts a bee skin recolours

    public BeeKind Kind { get; private set; }
    public bool IsRoyal { get; private set; }   // touched the Queen's aura: purple and powered up for RoyalTime seconds
    public const float RoyalTime = 3.5f;        // at least 3 seconds, so the player clearly sees the colour change
    private float royalUntil;
    private int royalPierces;                    // wasps a Royal bee can still push through
    private const int RoyalMaxPierces = 3;

    // isDead is set first when the bee is removed, so it can never hit two things in one physics step.
    public bool IsDead { get; private set; }

    // Take the touch sphere from the prefab's collider, then remove the physics parts (not needed any more).
    private void Awake()
    {
        obstacleLayer = LayerMask.NameToLayer("Obstacle");
        var sphere = GetComponent<SphereCollider>();
        float scale = transform.lossyScale.x;
        baseRadius = sphere != null ? sphere.radius * scale : 0.3f;
        touchCentre = sphere != null ? sphere.center : Vector3.zero;
        if (sphere != null) Destroy(sphere);
        var rb = GetComponent<Rigidbody>();
        if (rb != null) Destroy(rb);
        wings = GetComponent<WingFlap>();
        if (wings != null) wings.enabled = false;   // flapped from the crowd loop in Step
        if (BeeMerge.On) BeeMerge.Apply(this);   // phones: 8 parts become 4 (same look, far fewer draw calls)
        renderers = GetComponentsInChildren<Renderer>();
        normalScale = transform.localScale;
        var parts = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in renderers) if (r.enabled && (r.name == "Body" || r.name == "Head" || r.name == BeeMerge.BodyName)) parts.Add(r);
        skinParts = parts.ToArray();
    }

    // Called by BeeSpawner when the bee leaves the pool. Resets its state.
    public void Launch(Vector3 position, BeeSpawner owner, BeeKind kind = BeeKind.Normal)
    {
        Kind = kind;
        IsRoyal = false;
        royalUntil = 0f;
        hitsLeft = kind == BeeKind.Armored ? SpecialBees.ArmoredHits : 1;
        ApplyLook();
        spawner = owner;
        IsDead = false;
        usedGates.Clear();
        target = null;
        nextTargetTime = 0f;
        speedMultiplier = 1f;
        pushX = 0f;
        transform.SetPositionAndRotation(position, Quaternion.identity);
        contacts.Clear();
        if (trail != null) trail.Clear();   // start the trail at the muzzle, not where the bee was last time
    }

    private static readonly Color NormalTrail = new Color(1f, 0.85f, 0.35f, 0.55f);

    // Special and Royal bees are bigger and tinted, so the player can spot them in the swarm.
    private void ApplyLook()
    {
        float size = Kind == BeeKind.Armored ? 1.7f : Kind == BeeKind.Bomber ? 1.5f : 1f;
        if (IsRoyal) size *= 1.25f;
        transform.localScale = normalScale * size;

        bool tinted = Kind != BeeKind.Normal || IsRoyal;
        Color c = IsRoyal ? QueenBee.RoyalBeeTint : Kind == BeeKind.Armored ? SpecialBees.ArmoredColor : SpecialBees.BomberColor;
        int look = IsRoyal ? 3 : Kind == BeeKind.Armored ? 1 : Kind == BeeKind.Bomber ? 2 : 0;
        if (look != appliedLook) SetLook(look, c);
        if (trail != null)
        {
            if (!IsRoyal) trail.Clear();   // pooled bee: forget the old path (a bee turning Royal keeps its trail)
            // Every bee leaves a glowing streak so the swarm reads clearly on any lane; normal bees a short,
            // soft golden one, special and Royal bees a longer one in their colour.
            if (!tinted) c = NormalTrail;
            trail.emitting = true;
            trail.time = tinted ? 0.35f : 0.18f;
            trail.startColor = c;
            trail.endColor = new Color(c.r, c.g, c.b, 0f);
        }
    }

    // ---------- looks as shared materials ----------
    // The bee skin and the Armored / Bomber / Royal colours used to be per-bee property blocks. A property
    // block stops Unity's SRP Batcher from batching that object, so with hundreds of bees every part was a
    // full, separate draw. Now every look is a material made once and shared by all bees with that look:
    // the same colours, but the swarm batches (much cheaper to draw, especially on phones).
    private static readonly Dictionary<(Material, int, string, bool), Material> looks = new Dictionary<(Material, int, string, bool), Material>();
    private Material[][] originalMats;   // per renderer, as in the prefab
    private int appliedLook = -1;

    private void SetLook(int look, Color tintColor)
    {
        appliedLook = look;
        if (originalMats == null)
        {
            originalMats = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++) originalMats[i] = renderers[i].sharedMaterials;
        }
        SkinData skin = Skins.CurrentBee;
        bool skinned = skin != null && !skin.isDefault;
        for (int r = 0; r < renderers.Length; r++)
        {
            Renderer rend = renderers[r];
            bool skinPart = System.Array.IndexOf(skinParts, rend) >= 0;
            Material[] src = originalMats[r];
            var mats = new Material[src.Length];
            for (int i = 0; i < src.Length; i++) mats[i] = Variant(src[i], look, tintColor, skinned && skinPart ? skin : null);
            rend.sharedMaterials = mats;
        }
    }

    // The same values the property blocks used to set: skin texture / colour / metallic / smoothness on
    // the body and head, and the special colour on every part. Parts without _BaseColor (the outline) keep theirs.
    public static Material Variant(Material src, int look, Color tintColor, SkinData skin)
    {
        if (src == null || !src.HasProperty("_BaseColor")) return src;
        if (look == 0 && skin == null) return src;
        var key = (src, look, skin != null ? skin.name : "", true);
        if (looks.TryGetValue(key, out Material m) && m != null) return m;
        m = new Material(src) { name = src.name + " (look " + look + (skin != null ? " " + skin.name : "") + ")" };
        if (skin != null)
        {
            bool textured = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null;
            if (textured && skin.greyTexture != null) m.SetTexture("_BaseMap", skin.greyTexture);
            m.SetColor("_BaseColor", skin.tint);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", skin.metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", skin.smoothness);
        }
        if (look != 0) m.SetColor("_BaseColor", tintColor);
        looks[key] = m;
        return m;
    }
    // Graphics tiers: on the lower tiers only the bees nearest the camera draw a trail (GraphicsManager).
    public void SetTrailAllowed(bool allowed)
    {
        if (trail == null || trail.enabled == allowed) return;
        if (allowed) trail.Clear();   // start fresh, no streak from where it was switched off
        trail.enabled = allowed;
    }

    // Entered the Queen's aura: for RoyalTime seconds the bee is purple, a bit faster and pushes
    // through up to 3 wasps without dying. Then it turns back into a normal bee.
    private void BecomeRoyal()
    {
        IsRoyal = true;
        royalUntil = Time.time + RoyalTime;
        royalPierces = RoyalMaxPierces;
        ApplyLook();
    }

    private void EndRoyal()
    {
        IsRoyal = false;
        ApplyLook();
    }

    // Bounce mushroom: kick the bee sideways, away from the mushroom's centre.
    public void Bounce(float awayDirection, float strength)
    {
        pushX = Mathf.Sign(awayDirection) * strength;
        target = null;
    }

    public bool HasUsed(Component gate) => usedGates.Contains(gate);
    public void MarkUsed(Component gate) => usedGates.Add(gate);

    // Honey streams change the speed while the bee is inside them.
    public void SetSpeedMultiplier(float multiplier) => speedMultiplier = multiplier;

    // Hollow log: jump to the exit.
    public void TeleportTo(Vector3 position)
    {
        position.y = transform.position.y;
        transform.position = position;
        Teleported = true;   // the crowd loop must not test the path in between
        target = null;
        if (trail != null) trail.Clear();   // no streak across the log jump
    }

    public bool Teleported { get; set; }

    // One movement step, called by BeeSpawner for every bee each frame: forward at full speed,
    // sideways a little toward the chosen wasp (the same rules as the old physics step).
    public void Step(float dt)
    {
        if (IsDead) return;
        Vector3 pos = transform.position;
        GameTuning tuning = spawner.Tuning;
        if (QueenBee.AuraActive)
        {
            Vector3 d = pos - QueenBee.AuraCenter; d.y = 0f;
            if (d.sqrMagnitude <= QueenBee.AuraRadius * QueenBee.AuraRadius)
            {
                if (!IsRoyal) BecomeRoyal();
                else royalUntil = Time.time + RoyalTime;   // still inside the aura: the timer starts again
            }
        }
        if (IsRoyal && Time.time >= royalUntil) EndRoyal();
        if (Time.time >= nextTargetTime)
        {
            target = spawner.Wasps.FindTarget(pos, tuning.beeSeekAhead, tuning.beeSeekWidth);
            nextTargetTime = Time.time + tuning.beeRetargetTime;
        }

        float forward = spawner.BeeSpeed * speedMultiplier * (IsRoyal ? 1.2f : 1f);
        float side = 0f;
        if (target != null && !target.IsDead)
        {
            float dx = target.transform.position.x - pos.x;
            side = Mathf.Clamp(dx * tuning.beeSteerStrength, -tuning.beeMaxSideSpeed, tuning.beeMaxSideSpeed);
        }
        else if (spawner.Nest != null)
        {
            // No wasp to chase: near the nest (or after the win) the swarm curves in and converges on it.
            Vector3 nestPos = spawner.Nest.position;
            float dz = nestPos.z - pos.z;
            bool runOver = GameManager.Instance != null && GameManager.Instance.State == GameState.Won;
            if (dz > 0.5f && (dz < tuning.beeNestHomingDistance || runOver))
            {
                // Sideways speed that lands the bee on the nest's X just as it arrives.
                float timeLeft = dz / forward;
                float dx = nestPos.x - pos.x;
                side = Mathf.Clamp(dx / timeLeft, -tuning.beeNestHomingSpeed, tuning.beeNestHomingSpeed);
            }
        }
        // Bounce and wind: a bounced bee flies its new diagonal instead of steering; wind adds a drift.
        if (Mathf.Abs(pushX) > 0.5f) side = pushX;
        pushX = Mathf.MoveTowards(pushX, 0f, 3f * dt);
        side += WindGusts.X;
        // Never fly out over the lane walls.
        if ((pos.x > 3.6f && side > 0f) || (pos.x < -3.6f && side < 0f)) side = 0f;

        // Split lane: never steer into a wall; stay inside the path this bee is in.
        if (LaneDividers.TryGetPath(pos.z, pos.x, out float pathMin, out float pathMax))
        {
            float nextX = pos.x + side * dt;
            if (nextX < pathMin || nextX > pathMax) side = 0f;
        }
        Vector3 velocity = new Vector3(side, 0f, forward);
        // Move, and face where it is flying, so curving bees visibly turn.
        transform.SetPositionAndRotation(pos + velocity * dt, Quaternion.LookRotation(velocity));

        if (wings != null && !drawnByInstancer) wings.Tick();   // picture copies flap in the picture

        // A bee that passes the end of the lane goes back to the pool.
        if (transform.position.z > LaneProgress.BeeLimitZ(tuning.beeDespawnZ)) Despawn();
    }

    private WingFlap wings;

    // ---------- for BeeInstancer (the whole swarm drawn in a few instanced draws) ----------
    private MeshRenderer[] drawParts;
    private MeshFilter[] drawFilters;
    private bool drawnByInstancer;
    public MeshRenderer[] DrawParts { get { if (drawParts == null) CollectDrawParts(); return drawParts; } }
    public MeshFilter[] DrawFilters { get { if (drawParts == null) CollectDrawParts(); return drawFilters; } }

    private void CollectDrawParts()
    {
        var r = new List<MeshRenderer>(); var f = new List<MeshFilter>();
        foreach (MeshRenderer mr in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!mr.enabled) continue;   // the parts BeeMerge replaced
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            r.Add(mr); f.Add(mf);
        }
        drawParts = r.ToArray(); drawFilters = f.ToArray();
    }

    // The parts stop drawing themselves while the instancer draws them (they keep their state).
    public void SetDrawnByInstancer(bool on)
    {
        if (drawnByInstancer == on) return;
        drawnByInstancer = on;
        foreach (MeshRenderer r in DrawParts) r.enabled = !on;   // fully off: no bounds updates or culling for hidden parts
    }

    // Wasp: both lose 1 health. Nest: damage it. Rock: the bee is blocked.
    // Called by the crowd loop when the bee starts touching one of these (once per contact).
    public void Touch(Collider other)
    {
        if (IsDead || other == null) return;

        if (other.TryGetComponent(out Wasp wasp) || (other.attachedRigidbody != null && other.attachedRigidbody.TryGetComponent(out wasp)))
        {
            if (Kind == BeeKind.Bomber && !wasp.IsDead)
            {
                // Boom: every wasp close by is knocked out at once.
                spawner.Wasps.KnockoutAround(transform.position, SpecialBees.BomberRadius);
                FeedbackManager.Instance.BomberBlast(transform.position);
                Despawn();
                return;
            }
            if (wasp.TakeHit())
            {
                FeedbackManager.Instance.BeeMeetsWasp(transform.position);
                if (IsRoyal && royalPierces > 0) { royalPierces--; return; }   // Royal bees push through up to 3 wasps
                hitsLeft--;
                if (hitsLeft <= 0) Despawn();
            }
            return;
        }

        if (other.TryGetComponent(out BaseHealth nest) && nest.DamagedByBees)
        {
            if (nest.Invulnerable) { FeedbackManager.Instance.ShieldBlock(transform.position); Despawn(); return; }   // nest shield: bounce off
            int damage = Kind == BeeKind.Armored ? SpecialBees.ArmoredNestDamage
                       : Kind == BeeKind.Bomber ? SpecialBees.BomberNestDamage : spawner.Tuning.beeDamage;
            nest.TakeDamage(damage);
            if (Kind == BeeKind.Bomber) FeedbackManager.Instance.BomberBlast(transform.position);
            Despawn();
            return;
        }

        if (other.gameObject.layer == obstacleLayer)
            Despawn();
    }

    // Stop the bee and hand it back to the pool (only once).
    public void Despawn()
    {
        if (IsDead) return;
        IsDead = true;
        contacts.Clear();
        spawner.Release(this);
    }
}
