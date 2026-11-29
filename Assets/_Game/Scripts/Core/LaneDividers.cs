using System.Collections.Generic;
using UnityEngine;

// Split lanes: in some levels wooden walls run down the middle of the lane for a stretch, cutting it
// into 2 or 3 paths. Bees stay in the path they entered (they never steer through a wall), so the
// player has to aim bees into each path. Wasps spawn away from the walls and fly straight.
public static class LaneDividers
{
    public const float LaneHalfWidth = 3.75f;   // inside edge of the side walls
    private const float BeeMargin = 0.3f;       // bees keep this far from a wall
    private static readonly List<DividerSetup> active = new List<DividerSetup>();

    // Statics survive between Play sessions in the Editor: start empty.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => active.Clear();

    // LevelLoader calls this with the level's dividers.
    public static void Set(List<DividerSetup> dividers)
    {
        active.Clear();
        if (dividers != null) active.AddRange(dividers);
    }

    // Wall X positions: 2 paths = one wall in the middle, 3 paths = two walls.
    // Made once and reused: bees ask for these every physics step, so a new array each time
    // created garbage (the Profiler showed it in Bee.FixedUpdate).
    private static readonly float[] TwoPathWalls = { 0f };
    private static readonly float[] ThreePathWalls = { -LaneHalfWidth / 3f, LaneHalfWidth / 3f };
    public static float[] WallsFor(int paths) => paths >= 3 ? ThreePathWalls : TwoPathWalls;

    // Inside a split stretch? Then give the left/right limits of the path that x is in.
    public static bool TryGetPath(float z, float x, out float min, out float max)
    {
        min = -LaneHalfWidth; max = LaneHalfWidth;
        foreach (DividerSetup d in active)
        {
            if (z < d.zStart - 0.5f || z > d.zEnd) continue;
            foreach (float wall in WallsFor(d.paths))
            {
                if (wall < x) min = Mathf.Max(min, wall);
                else max = Mathf.Min(max, wall);
            }
            min += BeeMargin; max -= BeeMargin;
            return true;
        }
        return false;
    }

    // Wasp spawn: push x away from any wall so a wasp never flies through one.
    public static float AwayFromWalls(float x, float margin = 0.7f)
    {
        foreach (DividerSetup d in active)
            foreach (float wall in WallsFor(d.paths))
                if (Mathf.Abs(x - wall) < margin) x = wall + (x < wall ? -margin : margin);
        return x;
    }

    // Inside a split stretch: move x to the centre of the nearest path (Lucky Blooms use this).
    public static float SnapToPathCenter(float z, float x)
    {
        int paths = PathsAt(z);
        if (paths <= 1) return x;
        float width = LaneHalfWidth * 2f / paths;
        int index = Mathf.Clamp(Mathf.FloorToInt((x + LaneHalfWidth) / width), 0, paths - 1);
        return -LaneHalfWidth + width * (index + 0.5f);
    }

    // A flower inside a 3-path stretch is shrunk a little so it fits its path.
    public static int PathsAt(float z)
    {
        foreach (DividerSetup d in active)
            if (z >= d.zStart - 1f && z <= d.zEnd + 1f) return d.paths;
        return 1;
    }
}
