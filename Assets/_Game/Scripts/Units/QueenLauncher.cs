using System;
using UnityEngine;

// The booster: every bee fired adds 1 to the meter. When the meter is full and the player
// lets go of the mouse / finger, the Queen Bee is launched from the cannon and the meter empties.
public class QueenLauncher : MonoBehaviour
{
    [SerializeField] private GameTuning tuning;
    [SerializeField] private BeeSpawner beeSpawner;
    [SerializeField] private QueenBee queen;        // one Queen in the scene, reused every launch
    [SerializeField] private Transform muzzle;

    private int charge;
    private bool queued;   // released while she could not launch yet: she goes as soon as she can

    public event Action<float, bool> OnChargeChanged;   // (0..1, ready) for the HUD meter
    public bool IsReady => charge >= tuning.boosterBees;
    public bool IsQueued => queued;

    private void OnEnable() { beeSpawner.OnBeeFired += AddCharge; }
    private void OnDisable() { beeSpawner.OnBeeFired -= AddCharge; }

    // One bee fired = one step of charge (stops at full). It keeps charging while the Queen is
    // flying, so the next Queen is already filling up as soon as the last one leaves.
    private void AddCharge()
    {
        if (IsReady) return;
        charge++;
        Notify();
        if (IsReady) FeedbackManager.Instance.QueenReady();   // a sound the moment the meter fills
    }

    // Full meter + finger released while playing = launch. A release that comes while the last
    // Queen is still flying (or during the stage change) is remembered, not lost: the new Queen
    // launches by herself the moment the way is clear.
    private void Update()
    {
        GameManager game = GameManager.Instance;
        if (!IsReady || game.State != GameState.Playing) return;
        if (PointerInput.ReleasedThisFrame || KeyboardInput.FireReleasedThisFrame) queued = true;
        if (!queued || queen.IsFlying || game.StageTransition) return;   // one Queen at a time
        queen.Launch(muzzle.position);
        charge = 0;
        queued = false;
        Notify();
    }

    private void Notify() => OnChargeChanged?.Invoke(Mathf.Clamp01((float)charge / tuning.boosterBees), IsReady);

    // Restart: empty meter, Queen back in her box.
    public void ResetForNewRun()
    {
        charge = 0;
        queued = false;
        queen.Retire();
        Notify();
    }
}
