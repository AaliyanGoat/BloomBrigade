using UnityEngine;

// All the numbers that tune how the game feels, in one asset (no magic numbers in code).
[CreateAssetMenu(fileName = "GameTuning", menuName = "Bloom Brigade/Game Tuning")]
public class GameTuning : ScriptableObject
{
    [Header("Cannon (card M1)")]
    public float dragSensitivity = 0.012f;   // units moved per pixel dragged
    public float maxSlideSpeed = 14f;        // units per second
    public float minX = -3.5f;
    public float maxX = 3.5f;
    public float maxTilt = 10f;              // degrees the cannon leans while moving
    public float tiltSmoothing = 12f;        // how fast the tilt follows
    public float keyboardSlideSpeed = 9f;    // units per second with the arrow keys

    [Header("Bees (card M2)")]
    public float fireRate = 4f;              // bees per second
    public float beeSpeed = 6f;              // units per second
    public int beeDamage = 1;                // damage to the nest
    public int maxActiveBees = 400;
    public int poolPrewarm = 200;
    public float beeDespawnZ = 41f;          // bees past this line go back to the pool
    public float beeSeekAhead = 6f;          // a bee looks this far ahead for a wasp...
    public float beeSeekWidth = 2.2f;        // ...and this far to each side
    public float beeSteerStrength = 2f;      // how hard it turns toward the wasp
    public float beeMaxSideSpeed = 2.2f;     // units per second sideways (keeps the stream mostly straight)
    public float beeRetargetTime = 0.2f;     // seconds between target searches (cheaper than every frame)
    public float beeNestHomingDistance = 14f; // with no wasp to chase, bees this close to the nest curve into it
    public float beeNestHomingSpeed = 4f;     // max sideways speed while curving into the nest

    [Header("Wasps (card M4)")]
    public float waspDespawnZ = -2f;         // safety line behind the hive

    [Header("Queen Bee booster")]
    public int boosterBees = 40;             // bees fired to fill the meter
    public float queenSpeed = 3.5f;          // units per second (slower than a bee)
    public int queenHealth = 12;             // wasp health she can knock out before she is spent
    public int queenNestDamage = 20;         // damage when she reaches the nest

    [Header("Difficulty (balance against upgrades)")]
    public float extraWaspsPerUpgrade = 0.02f;   // +2% wasps per upgrade level bought (all upgrades)
    public float speedPerUpgrade = 0.008f;       // +0.8% wasp speed per upgrade level
    public int upgradesPerExtraHealth = 30;      // every 30 upgrade levels, wasps get +1 health
    public float rampInterval = 25f;             // inside a level, every 25 s the waves get stronger...
    public int rampExtraWasps = 1;               // ...by one extra wasp per wave...
    public float rampSpeedStep = 0.05f;          // ...and 5% more speed...
    public int rampMaxSteps = 2;                 // ...up to 2 times
    public float maxSpeedMultiplier = 1.4f;

    [Header("Big waves (with Lucky Blooms to fight them)")]
    public float bigWaveFirst = 20f;             // first big wave after 20 s...
    public float bigWaveInterval = 30f;          // ...then every 30 s
    public int bigWaveBase = 6;                  // wasps in a big wave = base + level number
    public int bigWaveLuckyBlooms = 2;           // golden multipliers that appear with it

    [Header("Honey (section 4.4)")]
    public int honeyPerQuarter = 10;         // each quarter of nest health lost
    public int winBonusPerLevel = 30;        // x level number on a win
    public int honeyDropValue = 10;
}
