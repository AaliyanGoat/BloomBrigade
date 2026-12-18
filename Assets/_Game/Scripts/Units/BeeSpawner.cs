using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

// Card M2: owns the bee pool, fires bees while the finger is held, and gives flowers their bonus bees.
public class BeeSpawner : MonoBehaviour
{
    [SerializeField] private GameTuning tuning;
    [SerializeField] private Bee beePrefab;
    [SerializeField] private Transform muzzle;        // where bees leave the cannon
    [SerializeField] private Transform beeContainer;  // keeps the Hierarchy tidy
    [SerializeField] private ScalePunch cannonPunch;  // feedback on every shot
    [SerializeField] private CannonRecoil recoil;     // kicks back on every shot
    [SerializeField] private WaspSpawner waspSpawner; // bees ask it for the nearest wasp to steer toward
    [SerializeField] private Transform nest;          // bees curve into it at the end of the lane
    [SerializeField] private float laneHalfWidth = 3.75f;

    private ObjectPool<Bee> pool;
    private readonly List<Bee> activeBees = new List<Bee>();
    private float nextFireTime;
    private bool wasFiring;
    private int shotCount;                 // counts shots so every Nth one can be a special bee
    private int armoredEvery, bomberEvery; // read from the save at the start of each run (0 = locked)

    public GameTuning Tuning => tuning;
    public WaspSpawner Wasps => waspSpawner;
    public Transform Nest => nest;
    public int ActiveCount => activeBees.Count;
    public IReadOnlyList<Bee> ActiveBees => activeBees;   // for the shadow copies
    public float FireRate { get; private set; }   // base + Fire rate upgrade (from PlayerStats)
    public float BeeSpeed { get; private set; }   // base + Bee speed upgrade (from PlayerStats)
    public event System.Action OnBeeFired;        // the Queen meter fills by one per shot
    public bool IsFiring => wasFiring;            // bees are leaving the cannon right now (read by HiveAnimator)

    // Build the pool and create poolPrewarm bees up front so play never has to Instantiate.
    private void Awake()
    {
        gameObject.AddComponent<BeeImpostors>().Init(this, beePrefab);   // Low / Lowest: the swarm as picture copies
        pool = new ObjectPool<Bee>(
            () => Instantiate(beePrefab, beeContainer),
            bee => bee.gameObject.SetActive(true),
            bee => bee.gameObject.SetActive(false),
            bee => { if (bee != null) Destroy(bee.gameObject); },   // already gone when Play mode stops
            true, tuning.poolPrewarm, tuning.maxActiveBees);

        var warm = new List<Bee>();
        for (int i = 0; i < tuning.poolPrewarm; i++) warm.Add(pool.Get());
        foreach (Bee bee in warm) pool.Release(bee);
    }

    // While Playing and held: one bee every 1 / fireRate seconds. Release stops at once.
    private void Update()
    {
        bool held = PointerInput.IsHeld || KeyboardInput.FireHeld;   // mouse / finger or Space
        bool firing = GameManager.Instance.State == GameState.Playing && !GameManager.Instance.StageTransition && held;
        if (firing && !wasFiring) nextFireTime = Time.time;   // first bee fires immediately
        wasFiring = firing;
        if (firing)
        {
            while (Time.time >= nextFireTime)
            {
                Fire();
                nextFireTime += 1f / FireRate;
            }
        }
        MoveBees(Time.deltaTime);
    }

    // ---------- crowd loop: every bee moved and checked here, no physics engine ----------
    private readonly List<Collider> solids = new List<Collider>();   // nest + rocks (refreshed each run)
    private bool solidsReady;
    private readonly List<Object> touching = new List<Object>();

    private void MoveBees(float dt)
    {
        if (dt <= 0f || activeBees.Count == 0) return;
        if (!solidsReady) FindSolids();
        Physics.SyncTransforms();   // sliding gates, wasps and the nest are where they look
        CacheBoxes();

        // Backwards: a bee that is removed this frame leaves the list; new bees (from flowers) wait a frame.
        for (int i = activeBees.Count - 1; i >= 0; i--)
        {
            if (i >= activeBees.Count) continue;
            Bee bee = activeBees[i];
            if (bee.IsDead) continue;
            Vector3 from = bee.TouchPoint;
            bee.Teleported = false;
            bee.Step(dt);
            if (bee.IsDead) continue;
            Vector3 to = bee.TouchPoint;
            if (bee.Teleported) from = to;   // a log jump: only the exit counts
            CheckTouches(bee, from, to);
        }
    }

    // Each collider's box, read from the engine ONCE per frame (not once per bee per sub-step).
    // An empty box (min > max) marks a collider that is off. Only bees inside a box run the exact test.
    private readonly List<Bounds> zoneBoxes = new List<Bounds>(), waspBoxes = new List<Bounds>(), solidBoxes = new List<Bounds>();
    private static readonly Bounds Off = new Bounds(new Vector3(0f, -100000f, 0f), Vector3.zero);
    private static Bounds BoxOf(Collider c) => c != null && c.enabled && c.gameObject.activeInHierarchy ? c.bounds : Off;
    private void CacheBoxes()
    {
        zoneBoxes.Clear(); waspBoxes.Clear(); solidBoxes.Clear();
        var zones = BeeZones.All;
        for (int z = 0; z < zones.Count; z++) zoneBoxes.Add(zones[z] != null ? BoxOf(zones[z].ZoneShape) : Off);
        var list = waspSpawner.ActiveWasps;
        for (int w = 0; w < list.Count; w++) waspBoxes.Add(list[w] != null && !list[w].IsDead ? BoxOf(list[w].Shape) : Off);
        for (int k = 0; k < solids.Count; k++) solidBoxes.Add(BoxOf(solids[k]));
    }
    private static bool InBox(List<Bounds> boxes, int count, int i, Vector3 p, float r)
    {
        if (count != boxes.Count) return true;   // the list changed this frame: use the exact test
        Bounds b = boxes[i];
        Vector3 d = p - b.center, e = b.extents;
        return Mathf.Abs(d.x) <= e.x + r && Mathf.Abs(d.y) <= e.y + r && Mathf.Abs(d.z) <= e.z + r;
    }

    // Test the path in steps no longer than the bee's radius, so a fast bee can never skip a thin gate.
    private void CheckTouches(Bee bee, Vector3 from, Vector3 to)
    {
        float r = bee.Radius;
        int steps = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(from, to) / Mathf.Max(0.05f, r)), 1, 8);
        touching.Clear();
        for (int s = 1; s <= steps; s++)
        {
            Vector3 p = Vector3.Lerp(from, to, (float)s / steps);
            // Gates (flowers, thorns, mushrooms, logs, hedges, honey).
            var zones = BeeZones.All;
            for (int z = 0; z < zones.Count; z++)
            {
                IBeeZone zone = zones[z];
                if (!InBox(zoneBoxes, zones.Count, z, p, r) || zone == null || !BeeZones.Overlaps(zone.ZoneShape, p, r)) continue;
                var key = (Object)zone;
                if (!touching.Contains(key)) touching.Add(key);
                if (bee.contacts.Contains(key)) continue;
                bee.contacts.Add(key);
                zone.BeeEnter(bee);
                if (bee.IsDead || bee.Teleported) return;
            }
            // Wasps.
            var list = waspSpawner.ActiveWasps;
            for (int w = list.Count - 1; w >= 0; w--)
            {
                if (w >= list.Count || !InBox(waspBoxes, list.Count, w, p, r)) continue;
                Wasp wasp = list[w];
                if (wasp == null || wasp.IsDead) continue;
                Collider wc = wasp.Shape;
                if (!BeeZones.Overlaps(wc, p, r)) continue;
                if (!touching.Contains(wc)) touching.Add(wc);
                if (bee.contacts.Contains(wc)) continue;
                bee.contacts.Add(wc);
                bee.Touch(wc);
                if (bee.IsDead) return;
            }
            // The nest and rocks.
            for (int k = 0; k < solids.Count; k++)
            {
                if (!InBox(solidBoxes, solids.Count, k, p, r)) continue;
                Collider c = solids[k];
                if (!BeeZones.Overlaps(c, p, r)) continue;
                if (!touching.Contains(c)) touching.Add(c);
                if (bee.contacts.Contains(c)) continue;
                bee.contacts.Add(c);
                bee.Touch(c);
                if (bee.IsDead) return;
            }
        }
        // Whatever it stopped touching: leave (honey streams put the speed back).
        for (int c = bee.contacts.Count - 1; c >= 0; c--)
        {
            Object o = bee.contacts[c];
            if (touching.Contains(o)) continue;
            bee.contacts.RemoveAt(c);
            if (o is IBeeZone zone && o != null) zone.BeeExit(bee);
        }
    }

    // The nest's colliders and every rock (Obstacle layer) in the level.
    private void FindSolids()
    {
        solids.Clear();
        int obstacle = LayerMask.NameToLayer("Obstacle");
        if (nest != null)
            foreach (Collider c in nest.GetComponentsInChildren<Collider>(true))
                if (c.GetComponentInParent<BaseHealth>() != null) solids.Add(c);
        foreach (Collider c in FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (c.gameObject.layer == obstacle && !solids.Contains(c)) solids.Add(c);
        solidsReady = true;
    }

    // Shoot one bee from the muzzle, with a scale punch and a pop sound.
    private void Fire()
    {
        shotCount++;
        BeeKind kind = BeeKind.Normal;
        if (bomberEvery > 0 && shotCount % bomberEvery == 0) kind = BeeKind.Bomber;
        else if (armoredEvery > 0 && shotCount % armoredEvery == 0) kind = BeeKind.Armored;

        if (SpawnBee(muzzle.position, kind) == null) return;
        if (kind != BeeKind.Normal) FeedbackManager.Instance.SpecialBeeFired(muzzle.position, kind);
        cannonPunch.Punch();
        if (recoil != null) recoil.Kick();
        FeedbackManager.Instance.BeeFired(muzzle.position);
        OnBeeFired?.Invoke();
    }

    // Take a bee from the pool and launch it. Returns null if maxActiveBees are alive.
    private Bee SpawnBee(Vector3 position, BeeKind kind = BeeKind.Normal)
    {
        if (activeBees.Count >= tuning.maxActiveBees) return null;
        Bee bee = pool.Get();
        activeBees.Add(bee);
        bee.Launch(position, this, kind);
        return bee;
    }

    // Called by a flower: one bonus bee next to the bee that passed, already marked as having used it.
    public bool SpawnBonusBee(Vector3 nearPosition, FlowerGate flower, float spread)
    {
        Vector3 position = nearPosition;
        position.x = Mathf.Clamp(position.x + Random.Range(-spread, spread), -laneHalfWidth, laneHalfWidth);
        Bee bee = SpawnBee(position);
        if (bee == null) return false;
        bee.MarkUsed(flower);
        return true;
    }

    // A tapped honey pot: "count" bees appear around it and fly on from there.
    public void SpawnBeesAt(Vector3 position, int count, float spread = 0.8f)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 p = position;
            p.y = 0.5f;
            p.x = Mathf.Clamp(p.x + Random.Range(-spread, spread), -laneHalfWidth, laneHalfWidth);
            p.z += Random.Range(-0.4f, 0.4f);
            SpawnBee(p);
        }
    }

    // Called by Bee.Despawn: back into the pool.
    public void Release(Bee bee)
    {
        activeBees.Remove(bee);
        pool.Release(bee);
    }

    // Between stages: every bee in the air goes back to the pool.
    public void ClearBees()
    {
        for (int i = activeBees.Count - 1; i >= 0; i--) activeBees[i].Despawn();
    }

    // Restart: every bee in the air goes back to the pool, and the upgraded stats are read again.
    public void ResetForNewRun()
    {
        for (int i = activeBees.Count - 1; i >= 0; i--)
            activeBees[i].Despawn();
        wasFiring = false;
        solidsReady = false;   // rocks are placed by the level: look again
        shotCount = 0;
        armoredEvery = SpecialBees.ArmoredEvery;
        bomberEvery = SpecialBees.BomberEvery;
        FireRate = PlayerStats.FireRate;
        BeeSpeed = PlayerStats.BeeSpeed;
    }
}
