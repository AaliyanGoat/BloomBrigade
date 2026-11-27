using UnityEngine;

// The two special bees the player unlocks from reward cards. Their levels are stored in the save
// file like shop upgrades (by id), but they are NOT sold in the shop: cards are the only way to get them.
public enum BeeKind { Normal, Armored, Bomber }

public static class SpecialBees
{
    public const string ArmoredId = "armoredBee";
    public const string BomberId = "bomberBee";
    public const int MaxLevel = 5;

    public static int ArmoredLevel => SaveSystem.GetUpgradeLevel(ArmoredId);
    public static int BomberLevel => SaveSystem.GetUpgradeLevel(BomberId);

    // Armored Bee: survives 3 wasp hits and hits the nest for 3.
    public const int ArmoredHits = 3;
    public const int ArmoredNestDamage = 3;
    // Bomber Bee: blows up on the first wasp and knocks out every wasp nearby; hits the nest for 6.
    public const float BomberRadius = 2.4f;
    public const int BomberNestDamage = 6;

    public static readonly Color ArmoredColor = new Color(0.55f, 0.8f, 1f);
    public static readonly Color BomberColor = new Color(1f, 0.45f, 0.3f);

    // How many normal shots between two special bees. Level 0 = locked (never).
    // Armored: level 1 = every 12th shot ... level 5 = every 8th. Bomber: every 18th ... every 10th.
    public static int ArmoredEvery => ArmoredLevel <= 0 ? 0 : 13 - ArmoredLevel;
    public static int BomberEvery => BomberLevel <= 0 ? 0 : 20 - 2 * BomberLevel;

    // Free level from a reward card (never past MaxLevel).
    public static void LevelUp(string id)
    {
        SaveSystem.SetUpgradeLevel(id, Mathf.Min(MaxLevel, SaveSystem.GetUpgradeLevel(id) + 1));
        SaveSystem.Save();
    }
}
