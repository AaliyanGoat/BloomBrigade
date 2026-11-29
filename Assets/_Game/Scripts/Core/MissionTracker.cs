using UnityEngine;

// Game scene only: listens to gameplay events and reports them to Missions.
// Gameplay scripts do not know missions exist; they only raise their normal events.
public class MissionTracker : MonoBehaviour
{
    [SerializeField] private BaseHealth hive;   // a "perfect" win keeps the hive at full health

    private void Start()
    {
        FeedbackManager.Instance.OnWaspKilled += HandleKill;
        FeedbackManager.Instance.OnQueenLaunched += HandleQueen;
        FeedbackManager.Instance.OnSpecialBeeFired += HandleSpecialBee;
        GameManager.Instance.OnStateChanged += HandleStateChanged;
        Missions.OnCompleted += HandleCompleted;
    }

    private void OnDestroy()
    {
        if (FeedbackManager.Instance != null)
        {
            FeedbackManager.Instance.OnWaspKilled -= HandleKill;
            FeedbackManager.Instance.OnQueenLaunched -= HandleQueen;
            FeedbackManager.Instance.OnSpecialBeeFired -= HandleSpecialBee;
        }
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= HandleStateChanged;
        Missions.OnCompleted -= HandleCompleted;
    }

    private void HandleKill(Vector3 position) => Missions.Add(MissionType.KillWasps, 1);
    private void HandleQueen() => Missions.Add(MissionType.LaunchQueen, 1);
    private void HandleSpecialBee() => Missions.Add(MissionType.FireSpecialBees, 1);

    // End of a run: wins, stars, perfect wins and the honey earned. (GameManager saves right after.)
    private void HandleStateChanged(GameState state)
    {
        if (state != GameState.Won && state != GameState.Lost) return;
        GameManager game = GameManager.Instance;
        Missions.Add(MissionType.EarnHoney, game.HoneyEarned);
        if (state != GameState.Won) return;
        Missions.Add(MissionType.WinLevels, 1);
        if (game.StarsEarned >= 3) Missions.Add(MissionType.ThreeStarWins, 1);
        if (hive.CurrentHealth >= hive.MaxHealth) Missions.Add(MissionType.PerfectWins, 1);
        SaveSystem.Save();
    }

    private void HandleCompleted(MissionData mission)
    {
        FeedbackManager.Instance.MissionComplete(mission);
    }
}
