using TMPro;
using UnityEngine;

// Wind levels: every few seconds a gust blows left or right for a while, pushing every bee sideways
// (bees read WindGusts.X each physics step). Leaves stream across the lane in the wind's direction
// and a sign at the top says which way it blows, so the player can aim against it.
public class WindGusts : MonoBehaviour
{
    public static float X { get; private set; }   // sideways speed added to every bee right now

    [SerializeField] private ParticleSystem leaves;   // streaks / leaves blown across the lane
    [SerializeField] private TextMeshProUGUI sign;    // ">>> WIND >>>" on the HUD
    [SerializeField] private float calmTime = 4f;
    [SerializeField] private float gustTime = 3.5f;
    [SerializeField] private float rampTime = 0.6f;   // gusts build up and die down smoothly

    private bool active;
    private float strength, timer, direction = 1f;
    private bool gusting;

    // Statics survive between Play sessions in the Editor: start calm.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => X = 0f;

    // GameManager calls this once with the level.
    public void Setup(LevelData level)
    {
        active = level.wind;
        strength = level.windStrength;
        X = 0f;
        timer = calmTime;
        gusting = false;
        sign.gameObject.SetActive(false);
        var em = leaves.emission; em.enabled = false;
    }

    private void Update()
    {
        if (!active) return;
        var game = GameManager.Instance;
        if (game.State != GameState.Playing || game.StageTransition) { X = Mathf.MoveTowards(X, 0f, strength * Time.deltaTime * 2f); return; }

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            gusting = !gusting;
            timer = gusting ? gustTime : calmTime;
            if (gusting) direction = Random.value < 0.5f ? -1f : 1f;
        }

        float target = gusting ? direction * strength : 0f;
        X = Mathf.MoveTowards(X, target, strength / rampTime * Time.deltaTime);

        // Visuals follow the real wind.
        float power = Mathf.Abs(X) / Mathf.Max(0.01f, strength);
        var em = leaves.emission; em.enabled = power > 0.15f; em.rateOverTime = 60f * power;
        var vel = leaves.velocityOverLifetime; vel.x = new ParticleSystem.MinMaxCurve(X * 4f);
        sign.gameObject.SetActive(power > 0.15f);
        sign.text = X > 0f ? "WIND  >>>" : "<<<  WIND";
        sign.alpha = Mathf.Clamp01(power * 1.5f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 8f));
    }
}
