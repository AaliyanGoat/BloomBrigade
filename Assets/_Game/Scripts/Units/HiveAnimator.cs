using UnityEngine;

// Course topic (Animation): drives the hive cannon's Animator Controller (HiveCannon.controller).
// States: Idle (slow breathing), Firing (fast pulse while bees leave), Hit (squash when a wasp
// reaches the hive) and Celebrate (happy bounce when the nest is destroyed).
// The Animator sits on "AnimPivot", a child of the cannon model, so it never fights the scripts
// that tilt, recoil and punch the model itself.
public class HiveAnimator : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private BeeSpawner spawner;
    [SerializeField] private BaseHealth hive;

    private static readonly int FiringParam = Animator.StringToHash("Firing");
    private static readonly int HitParam = Animator.StringToHash("Hit");
    private static readonly int WinParam = Animator.StringToHash("Win");
    private static readonly int ResetParam = Animator.StringToHash("Reset");

    private void Start()
    {
        if (hive != null) hive.OnDamaged += OnHiveHit;
        GameManager.Instance.OnStateChanged += OnStateChanged;
    }

    private void OnDestroy()
    {
        if (hive != null) hive.OnDamaged -= OnHiveHit;
        if (GameManager.Instance != null) GameManager.Instance.OnStateChanged -= OnStateChanged;
    }

    // Idle <-> Firing follows the finger.
    private void Update()
    {
        animator.SetBool(FiringParam, spawner.IsFiring);
    }

    private void OnHiveHit() => animator.SetTrigger(HitParam);

    // Won: celebrate. A restart (Ready) sends it back to Idle.
    private void OnStateChanged(GameState state)
    {
        if (state == GameState.Won) animator.SetTrigger(WinParam);
        else if (state == GameState.Ready) animator.SetTrigger(ResetParam);
    }
}
