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

    public event Action<float, bool> OnChargeChanged;   // (0..1, ready) for the HUD meter
    public bool IsReady => charge >= tuning.boosterBees;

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

    // Full meter + finger released while playing = launch.
    private void Update()
    {
        if (!IsReady || queen.IsFlying || GameManager.Instance.State != GameState.Playing) return;   // one Queen at a time
        if (!PointerInput.ReleasedThisFrame && !KeyboardInput.FireReleasedThisFrame) return;
        queen.Launch(muzzle.position);
        charge = 0;
        Notify();
    }

    private void Notify() => OnChargeChanged?.Invoke(Mathf.Clamp01((float)charge / tuning.boosterBees), IsReady);

    // Restart: empty meter, Queen back in her box.
    public void ResetForNewRun()
    {
        charge = 0;
        queen.Retire();
        Notify();
    }
}
