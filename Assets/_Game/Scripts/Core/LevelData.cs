using System.Collections.Generic;
using UnityEngine;

// One asset per level: base health, what sits on the lane, and the wasp waves.
[CreateAssetMenu(fileName = "LevelData", menuName = "Bloom Brigade/Level Data")]
public class LevelData : ScriptableObject
{
    public int levelNumber = 1;
    public string levelName = "Meadow";
    [TextArea] public string hint = "";                  // shown in the intro banner before the level starts
    public AudioClip music;                              // empty = the normal game music (boss levels use their own)
    public Material skybox;                              // empty = the scene's normal day sky
    public TimeOfDay timeOfDay;                          // morning / noon / sunset / night (overrides skybox and sun below)
    public bool birdsong = true;                         // daytime ambience (off on the night boss levels)
    public Material laneMaterial;                        // ground of the fighting lane (empty = the normal grass)
    [Range(0f, 0.5f)] public float difficultyBonus;      // 0.1 = 10% harder: nest, hedges, camps, wave speed and wasp speed
                                                         // (rises a little every level: L1 0%, L2 2% ... L15 20%)

    // This level's bonus, plus Hard Mode's when it is switched on.
    public float Difficulty => difficultyBonus + (HardMode.On ? HardMode.Bonus : 0f);

    // A number made harder by this level's difficulty (e.g. nest health 300 at +10% = 330).
    public int Harder(int value) => Mathf.RoundToInt(value * (1f + Difficulty));

    // On phones the tip talks about fingers instead of the mouse and keys (empty = same tip everywhere).
    [TextArea] public string phoneHint = "";
    public string HintForDevice => Application.isMobilePlatform && !string.IsNullOrEmpty(phoneHint) ? phoneHint : hint;
    public Color sunColor = new Color(1f, 0.95f, 0.86f); // boss levels use a dim, blue "moonlight"
    public float sunIntensity = 1.25f;
    public int nestHealth = 100;
    public int hiveHealth = 100;
    public float targetTime = 45f;
    [Range(0f, 1f)] public float threeStarHive = 0.8f;   // hive health share needed for the 3rd star

    public List<FlowerSetup> flowers = new List<FlowerSetup>();
    public List<ThornSetup> thorns = new List<ThornSetup>();
    public List<HoneySetup> honeyStreams = new List<HoneySetup>();
    public List<LogSetup> logs = new List<LogSetup>();
    public List<Vector3> rocks = new List<Vector3>();
    public List<DividerSetup> dividers = new List<DividerSetup>();   // split-lane stretches (none in most levels)

    public bool hasHoneyDrop = true;
    public Vector3 honeyDropPosition = new Vector3(2.5f, 0.5f, 8f);

    public List<WaveSetup> waves = new List<WaveSetup>();

    [Header("Levels 11-15 mechanics")]
    public bool honeyPots;                               // golden pots appear; tap one for +5 bees
    public bool wind;                                    // gusts push bees left or right
    public float windStrength = 2.2f;                    // sideways speed of a full gust
    public List<Vector3> bumpers = new List<Vector3>();  // giant mushrooms that bounce bees sideways
    public bool night;                                   // dark lane, fireflies, glowing flowers
    public bool nestLockedByBoss;                        // the nest is shielded until the Wasp Empress falls

    [Header("Two stages: after the first nest falls, the hive moves up to a second nest")]
    public bool twoStages;
    public float stage2Distance = 46f;                                   // how far the hive and nest move up
    public int stage2NestHealth = 300;
    public List<FlowerSetup> stage2Flowers = new List<FlowerSetup>();   // positions are relative to stage 2 (add stage2Distance)
    public List<ThornSetup> stage2Thorns = new List<ThornSetup>();
    public List<WaveSetup> stage2Waves = new List<WaveSetup>();

    [Header("March level (the hive walks up a long lane)")]
    public bool march;
    public float marchLength = 100f;                       // lane length; the nest sits at the end
    public List<CampSetup> camps = new List<CampSetup>();  // fixed wasp groups that wait for the hive
    public List<HedgeSetup> hedges = new List<HedgeSetup>();

    // Rocks must sit in the top half of the lane (Z >= minRockZ), or bees shot from the hive
    // would hit them before reaching any wasp. Warn in the Inspector if a level breaks this rule.
    public const float MinRockZ = 20f;

    private void OnValidate()
    {
        foreach (Vector3 rock in rocks)
            if (rock.z < MinRockZ)
                Debug.LogWarning($"{name}: rock at Z {rock.z} is too close to the hive (keep Z >= {MinRockZ}).", this);
        foreach (LogSetup log in logs)
            if (log.entrance.z < MinRockZ)
                Debug.LogWarning($"{name}: log at Z {log.entrance.z} is too close to the hive (keep Z >= {MinRockZ}).", this);
    }
}

public enum GateType { Multiply, Add }

// Where one flower goes and how it behaves.
[System.Serializable]
public class FlowerSetup
{
    public GateType type = GateType.Multiply;
    public int value = 2;              // x2 or +5
    public int petalsMax = 20;
    public bool neverWilts = false;
    public Vector3 position = new Vector3(-2f, 0f, 14f);
    public float slideRange = 0f;      // 0 = does not move; 2 = slides 2 units left and right
    public float slideSpeed = 1.5f;    // units per second
}

// March levels: a group of wasps waiting at Z until the hive comes close.
[System.Serializable]
public class CampSetup
{
    public float z = 40f;
    public WaspData wasp;
    public int count = 10;
    public float width = 5f;   // spread across the lane
}

// March levels: a wall of tall grass across the lane that bees must cut through.
[System.Serializable]
public class HedgeSetup
{
    public float z = 30f;
    public int health = 30;
}

// A honey stream: bees inside go faster, wasps inside go slower.
[System.Serializable]
public class HoneySetup
{
    public Vector3 center = new Vector3(0f, 0f, 18f);
    public Vector2 size = new Vector2(2f, 8f);   // X wide, Z long
}

// A hollow log: bees entering at "entrance" come out at "exit".
[System.Serializable]
public class LogSetup
{
    public Vector3 entrance = new Vector3(-2.5f, 0.5f, 20f);
    public Vector3 exit = new Vector3(2.5f, 0.5f, 30f);
    public float slideRange = 0f;     // the whole log slides left/right (0 = still)
    public float slideSpeed = 1.2f;
    public float swapEvery = 0f;      // every N seconds the log spins and its exit swaps sides (0 = never)
}

// A thorn gate removes every second bee that passes. It can slide like a moving flower.
[System.Serializable]
public class ThornSetup
{
    public Vector3 position = new Vector3(0f, 0f, 10f);
    public float slideRange = 2.5f;
    public float slideSpeed = 2f;
}

// Split lane: wooden walls from zStart to zEnd cut the lane into 2 or 3 paths.
[System.Serializable]
public class DividerSetup
{
    public float zStart = 12f;
    public float zEnd = 24f;
    [Range(2, 3)] public int paths = 2;
}

// A repeating wave: "count" wasps every "interval" seconds, starting after "firstDelay".
[System.Serializable]
public class WaveSetup
{
    public WaspData wasp;
    public int count = 3;
    public float interval = 4f;
    public float firstDelay = 2f;
}
