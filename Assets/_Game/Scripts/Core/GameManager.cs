using System;
using UnityEngine;
using UnityEngine.EventSystems;

public enum GameState { Ready, Playing, Paused, Won, Lost }

// Owns the game state. Other scripts read State and listen to OnStateChanged.
// Also pays out honey, saves stars and unlocks the next level when a run ends.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene references")]
    [SerializeField] private LevelLoader levelLoader;
    [SerializeField] private CannonController cannon;
    [SerializeField] private BeeSpawner beeSpawner;
    [SerializeField] private WaspSpawner waspSpawner;
    [SerializeField] private HoneyCounter honeyCounter;
    [SerializeField] private QueenLauncher queenLauncher;
    [SerializeField] private LuckyBloomSpawner luckyBloom;
    [SerializeField] private MarchController march;
    [SerializeField] private BaseHealth hive;
    [SerializeField] private BaseHealth nest;
    [SerializeField] private Renderer laneFloor;
    [SerializeField] private WindGusts wind;              // Levels 11-15 mechanics (each switches itself off when unused)
    [SerializeField] private HoneyPotSpawner honeyPots;
    [SerializeField] private NightMood nightMood;
    [SerializeField] private Butterflies butterflies;     // living world (daytime only)
    [SerializeField] private BirdFlocks birds;   // its material changes per level (grass, cobblestone, leaves)

    public event Action<GameState> OnStateChanged;

    public GameState State { get; private set; } = GameState.Ready;
    public LevelData Level { get; private set; }
    public int LevelIndex { get; private set; }
    public float ElapsedTime { get; private set; }
    public int StarsEarned { get; private set; }
    public int HoneyEarned { get; private set; }        // honey from this run (before the ad)
    public bool AdRewardClaimed { get; private set; }
    public int ChallengeBonus { get; private set; }      // online daily challenge honey paid for this win (0 if none)
    public bool NewBest { get; private set; }
    public int Stage { get; private set; } = 1;          // two-stage levels: 1, then 2
    public bool StageTransition { get; private set; }    // true while moving up to stage 2 (no firing, no waves)
    private Vector3 nestStartPosition;            // won with more stars or a faster time than before
    public bool HasNextLevel => LevelIndex + 1 < GameCatalog.Instance.levels.Count;

    // Pick the level chosen in the menu (Level 1 when the Game scene is played directly).
    private void Awake()
    {
        Instance = this;
        LevelIndex = SceneLoader.LevelIndex;
        Level = GameCatalog.Instance.levels[LevelIndex];
    }

    // Listen to both bases, build the level and get ready.
    private void Start()
    {
        hive.OnDestroyed += HandleHiveDestroyed;
        nest.OnDestroyed += HandleNestDestroyed;
        nestStartPosition = nest.transform.position;
        levelLoader.Build(Level);
        march.Build(Level);
        if (wind != null) wind.Setup(Level);
        if (honeyPots != null) honeyPots.Setup(Level);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayMusic(Level.music);   // boss levels have their own track
            AudioManager.Instance.SetAmbience(Level.birdsong);
        }
        ApplyLevelMood();
        if (nightMood != null) nightMood.Apply(Level);   // after the time of day, so night levels end up darker
        bool daytime = !Level.night && (Level.timeOfDay == null || !Level.timeOfDay.isNight);
        Shader.SetGlobalFloat("_BB_NightGlow", daytime ? 0f : 1f);   // enemy outlines glow on dark levels
        if (butterflies != null) butterflies.Setup(daytime);
        if (birds != null) birds.Setup(daytime);
        ResetRun();
    }

    private void OnDestroy()
    {
        if (hive != null) hive.OnDestroyed -= HandleHiveDestroyed;
        if (nest != null) nest.OnDestroyed -= HandleNestDestroyed;
    }

    // Ready: wait for a tap that is not on a button. Playing: run the timer.
    private void Update()
    {
        bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        bool tapped = (PointerInput.PressedThisFrame && !overUI) || KeyboardInput.FirePressedThisFrame;
        if (State == GameState.Ready && tapped && !GuideUI.Blocking)   // not while the Queen tells the story
            SetState(GameState.Playing);
        else if (State == GameState.Playing)
            ElapsedTime += Time.deltaTime;

        if (KeyboardInput.BackPressedThisFrame) HandleBack();
    }

    // Android Back button (Escape on PC): pause while playing, resume while paused, and leave
    // for the menu from the start screen or the results. The victory page handles it by itself.
    private void HandleBack()
    {
        if (VictoryScreen.IsOpen || GuideUI.Blocking) return;
        switch (State)
        {
            case GameState.Playing: Pause(); break;
            case GameState.Paused: Resume(); break;
            default: GoToMenu(); break;
        }
    }

    // Pause button: freeze the game. Buttons still work because UI ignores timeScale.
    public void Pause()
    {
        if (State != GameState.Playing) return;
        Time.timeScale = 0f;
        SetState(GameState.Paused);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        Time.timeScale = 1f;
        SetState(GameState.Playing);
    }

    // Retry button: same level again, without reloading the scene.
    public void Restart()
    {
        Time.timeScale = 1f;
        ResetRun();
    }

    // Sky and sunlight for this level (boss levels are at night).
    private void ApplyLevelMood()
    {
        if (laneFloor != null && Level.laneMaterial != null) laneFloor.sharedMaterial = Level.laneMaterial;
        var baked = FindAnyObjectByType<LightmapSets>();
        if (baked != null) baked.Apply(Level.timeOfDay);   // the scenery's baked light for this time of day
        if (Level.timeOfDay != null) { Level.timeOfDay.Apply(); return; }   // the journey through the day
        if (Level.skybox != null) RenderSettings.skybox = Level.skybox;
        if (Level.laneMaterial != null && laneFloor != null) laneFloor.sharedMaterial = Level.laneMaterial;
        Light sun = RenderSettings.sun;
        if (sun == null) return;
        sun.color = Level.sunColor;
        sun.intensity = Level.sunIntensity;
    }

    public void NextLevel() => SceneLoader.LoadLevel(LevelIndex + 1);
    public void GoToMenu() => SceneLoader.LoadMenu();
    public void GoToShop() => SceneLoader.LoadMenu(true);

    // Puts every system back to its start values (upgrades are read again here).
    private void ResetRun()
    {
        ElapsedTime = 0f;
        StarsEarned = 0;
        HoneyEarned = 0;
        AdRewardClaimed = false;
        ChallengeBonus = 0;
        NewBest = false;
        StopAllCoroutines();   // a restart during the stage change cancels it
        Stage = 1;
        StageTransition = false;
        if (Level.twoStages) nest.transform.position = nestStartPosition;   // back to stage 1
        beeSpawner.ResetForNewRun();
        waspSpawner.ResetForNewRun();
        cannon.ResetForNewRun();
        levelLoader.ResetForNewRun();
        hive.ResetForNewRun(Level.hiveHealth + PlayerStats.HiveHealthBonus);
        nest.ResetForNewRun(Level.Harder(Level.nestHealth));
        honeyCounter.ResetForNewRun();
        if (honeyPots != null) honeyPots.ResetForNewRun();
        queenLauncher.ResetForNewRun();
        luckyBloom.ResetForNewRun();
        march.ResetForNewRun();   // after the wasp spawner, so camps are spawned into a clean lane
        nest.Invulnerable = Level.nestLockedByBoss;   // Level 15: shielded until the Empress falls (set after the wasps are cleared)
        SetState(GameState.Ready);
    }

    private void HandleNestDestroyed()
    {
        if (State != GameState.Playing) return;
        if (Level.twoStages && Stage == 1) { StartCoroutine(NextStage()); return; }
        honeyCounter.AddWinBonus(Level.levelNumber);
        StarsEarned = CountStars();
        EndRun(GameState.Won);
    }

    // The Empress fell (or left the lane): the nest shield drops.
    public void UnlockNest() => nest.Invulnerable = false;

    // Two-stage levels: the first nest fell. Slow motion on the shattering nest, the lane is cleared,
    // the hive and camera glide up to stage 2, the nest rebuilds there, and stage 2's waves begin.
    private System.Collections.IEnumerator NextStage()
    {
        Stage = 2;
        StageTransition = true;
        FeedbackManager.Instance.StageClear(nest.transform.position);
        honeyCounter.Add(15 * Level.levelNumber);   // stage bonus
        Time.timeScale = 0.3f;
        yield return new WaitForSecondsRealtime(0.9f);
        Time.timeScale = 1f;
        waspSpawner.KnockoutAll();
        beeSpawner.ClearBees();
        yield return new WaitForSeconds(0.6f);

        // The new nest appears at stage 2 while the camera glides up.
        nest.transform.position = nestStartPosition + Vector3.forward * Level.stage2Distance;
        nest.ResetForNewRun(Level.Harder(Level.stage2NestHealth));
        honeyCounter.NewNest();
        yield return march.AdvanceStage(Level.stage2Distance, 2.2f);

        FeedbackManager.Instance.StageStart();
        waspSpawner.StartWaves(Level.stage2Waves, ElapsedTime);
        StageTransition = false;
    }

    private void HandleHiveDestroyed()
    {
        if (State != GameState.Playing) return;
        EndRun(GameState.Lost);
    }

    // Bank the honey, save stars and unlock the next level (on a win), then change state.
    private void EndRun(GameState result)
    {
        HoneyEarned = honeyCounter.Honey;
        if (HardMode.On) HoneyEarned = Mathf.RoundToInt(HoneyEarned * HardMode.HoneyMultiplier);   // Hard Mode pays more
        if (result == GameState.Won)
        {
            // Compare with the old record before saving the new one. The first ever win does not count.
            float oldTime = SaveSystem.GetBestTime(LevelIndex);
            NewBest = oldTime > 0f && (StarsEarned > SaveSystem.GetStars(LevelIndex) || ElapsedTime < oldTime);
            SaveSystem.RecordResult(LevelIndex, StarsEarned, ElapsedTime);
            SaveSystem.Data.unlockedLevel = Mathf.Max(SaveSystem.Data.unlockedLevel, LevelIndex + 2);
            ChallengeBonus = OnlineChallenge.TryClaim(LevelIndex);   // online daily challenge (0 if not today's level)
        }
        PlayerStats.AddHoney(HoneyEarned);   // also saves to disk
        SetState(result);
    }

    // 1 star for winning, 2 for winning under the target time, 3 for also keeping enough hive health.
    private int CountStars()
    {
        int stars = 1;
        if (ElapsedTime > Level.targetTime) return stars;
        stars++;
        if ((float)hive.CurrentHealth / hive.MaxHealth >= Level.threeStarHive) stars++;
        return stars;
    }

    // Mock rewarded ad finished: pay this run's honey a second time (2x), only once.
    public void ClaimAdReward()
    {
        if (AdRewardClaimed || (State != GameState.Won && State != GameState.Lost)) return;
        AdRewardClaimed = true;
        PlayerStats.AddHoney(HoneyEarned);
    }

    // Graphics auto-detect: play the level with nothing able to win or lose (and nothing saved).
    public void StartForBenchmark()
    {
        nest.Invulnerable = true;
        hive.Invulnerable = true;
        SetState(GameState.Playing);
    }

    private void SetState(GameState newState)
    {
        State = newState;
        OnStateChanged?.Invoke(newState);
    }
}
