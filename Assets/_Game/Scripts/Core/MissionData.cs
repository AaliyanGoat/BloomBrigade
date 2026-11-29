using UnityEngine;

// What a mission counts.
public enum MissionType
{
    KillWasps,        // add 1 per wasp knocked out
    WinLevels,        // add 1 per win
    ThreeStarWins,    // add 1 per 3-star win
    PerfectWins,      // add 1 per win with the hive at full health
    ReachCombo,       // best combo ever (not added up)
    LaunchQueen,      // add 1 per Queen launch
    EarnHoney,        // add the honey earned in each run
    FireSpecialBees   // add 1 per Armored or Bomber bee fired
}

// One mission: a goal, how far it is, and the honey it pays. Edit the assets to change missions.
[CreateAssetMenu(fileName = "Mission", menuName = "Bloom Brigade/Mission")]
public class MissionData : ScriptableObject
{
    public string id = "kill100";             // key in the save file
    public string title = "Bee Swarm";
    public string description = "Knock out {0} wasps";   // {0} = target
    public MissionType type = MissionType.KillWasps;
    public int target = 100;
    public int reward = 100;                  // honey when claimed

    public string Description => string.Format(description, target);
}
