// How far the hive has marched up the lane (0 on normal levels). Bees, wasps, the Queen and
// Lucky Blooms add this to their fixed distances, so everything works on a moving hive.
public static class LaneProgress
{
    public static float Offset;   // hive Z now minus hive Z at the start
    public static float HiveZ;    // where the hive is now
    public static float BeeRange; // March levels: bees fly only this far ahead of the hive (0 = normal lane end)

    // Where bees (and the Queen) stop flying and return to the pool.
    public static float BeeLimitZ(float normalLimit) => BeeRange > 0f ? HiveZ + BeeRange : normalLimit + Offset;
}
