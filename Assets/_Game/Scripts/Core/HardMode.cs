// Hard Mode: unlocked by beating Level 15 (the Wasp Empress), switched on the world map.
// Every level gets +50% difficulty on top of its own bonus (stronger nests, bigger camps,
// faster and sooner waves), every wasp has +1 health, and runs pay 50% more honey.
public static class HardMode
{
    public const float Bonus = 0.5f;          // added to LevelData.difficultyBonus
    public const int ExtraWaspHealth = 1;
    public const float HoneyMultiplier = 1.5f;

    public static bool Unlocked => SaveSystem.GetStars(14) > 0;   // Level 15 won at least once
    public static bool On => Unlocked && SaveSystem.Data.hardMode;

    public static void Set(bool on)
    {
        SaveSystem.Data.hardMode = on;
        SaveSystem.Save();
    }
}
