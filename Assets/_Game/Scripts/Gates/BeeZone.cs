using System.Collections.Generic;
using UnityEngine;

// A place on the lane that reacts to bees passing through it (flower, thorn gate, mushroom, log,
// hedge, honey drop, honey stream). Bees have no physics: the crowd loop in BeeSpawner checks each
// bee against these zones' shapes and calls BeeEnter / BeeExit once per pass, exactly like a trigger.
public interface IBeeZone
{
    Collider ZoneShape { get; }          // the zone's trigger collider (used only for its shape)
    void BeeEnter(Bee bee);
    void BeeExit(Bee bee);
}

public static class BeeZones
{
    public static readonly List<IBeeZone> All = new List<IBeeZone>();

    public static void Register(IBeeZone zone) { if (!All.Contains(zone)) All.Add(zone); }
    public static void Unregister(IBeeZone zone) => All.Remove(zone);

    // The trigger collider on a zone (or its children); falls back to any collider.
    public static Collider FindShape(GameObject go)
    {
        Collider any = null;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true))
        {
            if (c.isTrigger) return c;
            if (any == null) any = c;
        }
        return any;
    }

    // Does a bee (a sphere at p with radius r) touch this collider's shape?
    public static bool Overlaps(Collider c, Vector3 p, float r)
    {
        if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) return false;
        Bounds b = c.bounds;
        Vector3 d = p - b.center, e = b.extents;
        if (Mathf.Abs(d.x) > e.x + r || Mathf.Abs(d.y) > e.y + r || Mathf.Abs(d.z) > e.z + r) return false;
        if (c is MeshCollider mc && !mc.convex) return true;   // concave meshes: the box test is the best we can do
        Vector3 closest = c.ClosestPoint(p);
        return (closest - p).sqrMagnitude <= r * r;
    }
}
