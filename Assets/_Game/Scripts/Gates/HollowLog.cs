using UnityEngine;

// A hollow log on the lane. Bees that fly into its entrance pop out of the exit log further up the lane.
// Optional extras from the LevelData: the whole log slides left and right, and every swapInterval
// seconds it spins around and its exit moves across to the other side of the lane.
public class HollowLog : MonoBehaviour, IBeeZone
{
    [SerializeField] private Transform exit;
    [SerializeField] private Transform entranceVisual;   // spins when the exit swaps sides
    [SerializeField] private float swapTime = 0.8f;      // seconds the exit takes to cross the lane

    private float originalExitX;
    private float swapInterval;
    private float nextSwap;
    private float exitX;          // where the exit is heading (flips sign on every swap)
    private float exitStartX;
    private float swapProgress = 1f;
    private float spinStart;

    // Called by LevelLoader with the values from the LevelData.
    public void Setup(Vector3 exitPosition, float swapEvery)
    {
        exit.position = exitPosition;
        originalExitX = exitPosition.x;
        swapInterval = swapEvery;
        ResetForNewRun();
    }

    // Each bee uses the log once.
    // Bees have no physics: the crowd loop in BeeSpawner calls BeeEnter / BeeExit (see BeeZone).
    private Collider zoneShape;
    public Collider ZoneShape => zoneShape != null ? zoneShape : (zoneShape = BeeZones.FindShape(gameObject));
    private void OnEnable() => BeeZones.Register(this);
    private void OnDisable() => BeeZones.Unregister(this);
    public void BeeExit(Bee bee) { }

    public void BeeEnter(Bee bee)
    {
        if (bee.IsDead || bee.HasUsed(this)) return;
        bee.MarkUsed(this);
        bee.TeleportTo(exit.position);
    }

    // Every swapInterval seconds: spin the entrance and slide the exit to the mirror side.
    private void Update()
    {
        if (swapInterval <= 0f || GameManager.Instance.State != GameState.Playing) return;
        float t = GameManager.Instance.ElapsedTime;
        if (t >= nextSwap)
        {
            nextSwap = t + swapInterval;
            exitStartX = exit.position.x;
            exitX = -exitX;
            swapProgress = 0f;
            spinStart = entranceVisual.localEulerAngles.y;
        }
        if (swapProgress >= 1f) return;
        swapProgress = Mathf.Min(1f, swapProgress + Time.deltaTime / swapTime);
        float eased = Mathf.SmoothStep(0f, 1f, swapProgress);
        Vector3 p = exit.position; p.x = Mathf.Lerp(exitStartX, exitX, eased); exit.position = p;
        entranceVisual.localRotation = Quaternion.Euler(0f, spinStart + 360f * eased, 0f);
    }

    // Restart: exit back on its starting side, entrance facing forward, timer from the beginning.
    public void ResetForNewRun()
    {
        Vector3 p = exit.position; p.x = originalExitX; exit.position = p;
        exitX = originalExitX;
        entranceVisual.localRotation = Quaternion.identity;
        swapProgress = 1f;
        nextSwap = swapInterval;
    }
}
