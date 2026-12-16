using UnityEngine;
using UnityEngine.Pool;

// One place that turns game moments into feedback (section 7.1): sounds, particles, number pops and shake.
// Prefabs such as Bee cannot hold scene references, so they reach it through Instance.
public class FeedbackManager : MonoBehaviour
{
    public static FeedbackManager Instance { get; private set; }

    [Header("Helpers")]
    [SerializeField] private CameraShake cameraShake;
    [SerializeField] private SfxPlayer sfx;
    [SerializeField] private ParticleSystem puffParticles;   // world-space system, we Emit at a point
    [SerializeField] private FloatingText floatingTextPrefab;
    [SerializeField] private Transform floatingTextContainer;
    [SerializeField] private ParticleFX fx;                  // muzzle, kill pop, shock ring, petals

    [Header("Tuning")]
    [SerializeField] private int puffCount = 8;
    [SerializeField] private float popHeight = 1.2f;          // number pops start above the action
    [SerializeField] private Color bonusColor = Color.yellow;
    [SerializeField] private Color honeyColor = new Color(1f, 0.65f, 0f);
    [SerializeField] private Color queenColor = new Color(0.85f, 0.45f, 1f);
    [SerializeField] private float firePitchJitter = 0.15f;

    [Header("Sound clips (empty slots are fine)")]
    [SerializeField] private AudioClip beeFire;
    [SerializeField] private AudioClip flowerPop;
    [SerializeField] private AudioClip flowerClose;
    [SerializeField] private AudioClip flowerOpen;
    [SerializeField] private AudioClip squish;
    [SerializeField] private AudioClip baseHit;
    [SerializeField] private AudioClip boom;
    [SerializeField] private AudioClip winJingle;
    [SerializeField] private AudioClip loseJingle;
    [SerializeField] private AudioClip queenReady;

    private ObjectPool<FloatingText> textPool;
    private Quaternion textFacing;

    // Set the singleton and build the floating text pool.
    private void Awake()
    {
        Instance = this;
        textPool = new ObjectPool<FloatingText>(
            () => Instantiate(floatingTextPrefab, floatingTextContainer),
            t => t.gameObject.SetActive(true),
            t => t.gameObject.SetActive(false),
            t => { if (t != null) Destroy(t.gameObject); });   // already gone when Play mode stops
        textFacing = cameraShake.transform.rotation;   // texts face the camera
    }

    // Bee leaves the cannon: soft pop at a slightly random pitch and a small glow at the muzzle.
    public void BeeFired(Vector3 muzzle)
    {
        sfx.Play(beeFire, firePitchJitter);
        fx.Muzzle(muzzle);
    }

    // A wasp was killed: spinning star pop.
    public event System.Action<Vector3> OnWaspKilled;   // the combo counter and missions listen
    public event System.Action OnQueenLaunched;         // missions listen
    public event System.Action OnSpecialBeeFired;       // missions listen

    public void WaspKilled(Vector3 position)
    {
        fx.Kill(position);
        OnWaspKilled?.Invoke(position);
    }

    // Combo milestone: a big gold "COMBO x20!" pops where the last wasp fell, with a small shake.
    public void ComboPop(Vector3 position, int combo, int honey)
    {
        PopText(position, $"COMBO x{combo}!  +{honey}", new Color(1f, 0.8f, 0.15f));
        sfx.Play(flowerPop);
        cameraShake.Shake(0.08f, 0.05f);
    }

    // March levels: a grass hedge was cut down.
    public void HedgeCut(Vector3 position, Color leafColor)
    {
        fx.Petals(position, leafColor);
        fx.Petals(position + Vector3.right * 2f, leafColor);
        fx.Petals(position + Vector3.left * 2f, leafColor);
        cameraShake.Shake(0.2f, 0.12f);
        sfx.Play(flowerClose);
        PopText(position, "Cut!", bonusColor);
    }

    // The Queen knocked out a wasp: shock ring.
    public void QueenShock(Vector3 position) => fx.Shock(position);

    // Bees multiplied: "+N" number pop and a bright pop sound.
    public void FlowerBonus(Vector3 position, int bonus)
    {
        PopText(position, "+" + bonus, bonusColor);
        sfx.Play(flowerPop, firePitchJitter);
    }

    public void FlowerClosed(Vector3 position) => sfx.Play(flowerClose);
    public void FlowerOpened(Vector3 position) => sfx.Play(flowerOpen);

    // Bee meets wasp: small particle puff and a squish.
    public void BeeMeetsWasp(Vector3 position)
    {
        var emit = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
        puffParticles.Emit(emit, puffCount);
        sfx.Play(squish, firePitchJitter);
    }

    public void HoneyCollected(Vector3 position, int amount) => PopText(position, "+" + amount + " honey", honeyColor);
    public void BaseHit() => sfx.Play(baseHit, firePitchJitter);

    // A base reached 0: camera shake and a boom.
    public void BaseDestroyed()
    {
        cameraShake.Shake();
        sfx.Play(boom);
    }

    // Queen Bee leaves the cannon: small shake and a big pop.
    public void QueenLaunched(Vector3 position)
    {
        Haptics.Medium();
        cameraShake.Shake(0.25f, 0.15f);
        sfx.Play(flowerOpen);
        PopText(position, "QUEEN!", queenColor);
        OnQueenLaunched?.Invoke();
        if (CameraDirector.Instance != null) CameraDirector.Instance.Kick(-5f);   // a short zoom in on her
    }

    // A special bee left the cannon: its name pops up in its colour.
    public void SpecialBeeFired(Vector3 muzzle, BeeKind kind)
    {
        OnSpecialBeeFired?.Invoke();
        bool armored = kind == BeeKind.Armored;
        PopText(muzzle, armored ? "ARMORED!" : "BOMBER!", armored ? SpecialBees.ArmoredColor : SpecialBees.BomberColor);
    }

    // Bomber Bee exploded: shock ring, kill pops, a thump and a small shake.
    public void BomberBlast(Vector3 position)
    {
        Haptics.Light();
        fx.Shock(position);
        fx.Kill(position);
        sfx.Play(boom, firePitchJitter);
        cameraShake.Shake(0.12f, 0.08f);
    }

    // The first Elite wasp of the run: warning banner and a thump.
    public void EliteWasp()
    {
        sfx.Play(boom);
        cameraShake.Shake(0.15f, 0.08f);
        if (Banner != null) Banner.ShowMessage("ELITE WASPS!", "Red armour, 6 hits each - send me in, or a Bomber Bee!", true, true);
    }

    // The nest is hurt badly and sends out a swarm: boom, shake and a warning banner.
    public void NestRage(Vector3 position, bool lastStand)
    {
        Haptics.Medium();
        if (CameraDirector.Instance != null) CameraDirector.Instance.Kick(lastStand ? 7f : 5f);   // zoom out: here they come
        sfx.Play(boom);
        cameraShake.Shake(0.3f, 0.18f);
        fx.Shock(position);
        if (Banner != null)
            Banner.ShowMessage(lastStand ? "LAST STAND!" : "THE NEST IS ANGRY!",
                lastStand ? "It throws everything it has - finish it!" : "It is sending a swarm - hold the line!", true, true);
    }

    // A mission was finished during play: a banner tells the player to claim it in the menu.
    public void MissionComplete(MissionData mission)
    {
        sfx.Play(queenReady);
        if (Banner != null) Banner.ShowMessage("MISSION COMPLETE!", $"{mission.title}: claim +{mission.reward} honey in Missions");
    }

    // Two-stage levels: the first nest fell.
    public void StageClear(Vector3 nestPosition)
    {
        Haptics.Heavy();
        sfx.Play(winJingle);
        cameraShake.Shake(0.4f, 0.25f);
        fx.Petals(nestPosition, new Color(1f, 0.8f, 0.2f));
        if (Banner != null) Banner.ShowMessage("STAGE 1 CLEAR!", "Well done! On to the next nest...", true, true);
    }

    // Two-stage levels: the second stage begins.
    public void StageStart()
    {
        sfx.Play(boom);
        if (CameraDirector.Instance != null) CameraDirector.Instance.Kick(5f);
        if (Banner != null) Banner.ShowMessage("STAGE 2!", "A bigger nest - knock it down to win!", true, true);
    }

    // The end of a wasp's knock-out: it bursts into pieces with a star pop.
    public void WaspShatter(Vector3 position)
    {
        fx.Shards(position);
        fx.Kill(position);
    }

    // A tough wasp (3+ hits) is knocked out: the whole game goes into slow motion for a moment.
    public void ToughKill(Vector3 position)
    {
        cameraShake.Shake(0.2f, 0.12f);
        if (CameraDirector.Instance != null) CameraDirector.Instance.Kick(-3f);
        HitStop(0.25f, 0.4f);
    }

    // Slow motion for "seconds" of real time. Only while playing normally, never on top of pause,
    // the stage change or the finishing shot, and not more often than once a second.
    private float nextHitStop;
    public void HitStop(float timeScale, float seconds)
    {
        var game = GameManager.Instance;
        if (Time.unscaledTime < nextHitStop || !Mathf.Approximately(Time.timeScale, 1f)) return;
        if (game == null || game.State != GameState.Playing || game.StageTransition) return;
        nextHitStop = Time.unscaledTime + 1f;
        StartCoroutine(HitStopRoutine(timeScale, seconds));
    }

    private System.Collections.IEnumerator HitStopRoutine(float timeScale, float seconds)
    {
        Time.timeScale = timeScale;
        yield return new WaitForSecondsRealtime(seconds);
        // Someone else (pause, win, stage change) may have changed it meanwhile: leave theirs alone.
        if (Mathf.Approximately(Time.timeScale, timeScale)) Time.timeScale = 1f;
    }

    // Honey pot levels: a pot pops up (soft sound), and bursts when tapped.
    public void HoneyPotAppears(Vector3 position)
    {
        sfx.Play(flowerOpen);
        if (Banner != null && GuideUI.Instance != null && GuideUI.Instance.Once("pot"))
            Banner.ShowMessage("HONEY POT!", "Tap it quick - it frees 5 bees!", false, true);
    }

    public void HoneyPotBurst(Vector3 position, int bees)
    {
        sfx.Play(flowerPop);
        fx.Petals(position, new Color(1f, 0.78f, 0.15f));
        fx.Kill(position);
        PopText(position, $"+{bees} BEES!", honeyColor);
        cameraShake.Shake(0.1f, 0.06f);
    }

    // A bee bounced off a mushroom: a boing, but not more often than every 0.08 s (many bees hit at once).
    private float nextBoing;
    public void MushroomBounce(Vector3 position)
    {
        if (Time.time < nextBoing) return;
        nextBoing = Time.time + 0.08f;
        sfx.Play(flowerPop, firePitchJitter);
        if (Banner != null && GuideUI.Instance != null && GuideUI.Instance.Once("mushroom"))
            Banner.ShowMessage("BOING!", "The mushrooms bounce my bees toward the side flowers!", false, true);
    }

    // ---------- Wasp Empress (Level 15) ----------
    private float nextBlock;
    // A bee hit a shield (hers or the nest's): a spark, not more often than every 0.1 s.
    public void ShieldBlock(Vector3 position)
    {
        if (Time.time < nextBlock) return;
        nextBlock = Time.time + 0.1f;
        fx.Muzzle(position);
    }

    public void EmpressArrives()
    {
        sfx.Play(boom);
        cameraShake.Shake(0.5f, 0.3f);
        if (CameraDirector.Instance != null) CameraDirector.Instance.Kick(6f);
        if (Banner != null) Banner.ShowMessage("THE WASP EMPRESS!", "There she is! Her nest is shielded while she lives - bring her down!", true, true);
    }

    public void EmpressSummons(Vector3 position)
    {
        fx.Shock(position);
        sfx.Play(queenReady, firePitchJitter);
    }

    public void EmpressShield(Vector3 position)
    {
        sfx.Play(boom);
        fx.Shock(position);
        HitStop(0.3f, 0.5f);
        if (Banner != null) Banner.ShowMessage("SHE RAISED A SHIELD!", "Only my sting or a Bomber Bee can break it!", true, true);
    }

    public void EmpressShieldBroken(Vector3 position)
    {
        sfx.Play(boom);
        fx.Petals(position, new Color(0.8f, 0.5f, 1f));
        cameraShake.Shake(0.35f, 0.2f);
        if (Banner != null) Banner.ShowMessage("SHIELD BROKEN!", "Now finish her!", true, true);
    }

    public void EmpressDefeated(Vector3 position, int honey)
    {
        Haptics.Heavy();
        sfx.Play(winJingle);
        fx.Petals(position, new Color(1f, 0.8f, 0.2f));
        cameraShake.Shake(0.6f, 0.35f);
        PopText(position, $"+{honey} honey", honeyColor);
        if (Banner != null) Banner.ShowMessage("EMPRESS DEFEATED!", "Her shield is down - finish the nest!", true, true);
    }

    // A Lucky Bloom bonus flower appeared.
    public void LuckyBloom(Vector3 position, int value, bool announce)
    {
        PopText(position, $"LUCKY x{value}!", honeyColor);
        fx.Petals(position, new Color(1f, 0.8f, 0.15f));
        sfx.Play(queenReady);
        // The title font draws "x" like "h", so the multiplier goes in the second line.
        if (announce && Banner != null) Banner.ShowMessage("LUCKY BLOOM!", $"Quick - fly through the golden flower for x{value} bees!", false, true);
    }

    // A big wave arrives: shake, boom and a warning banner.
    public void BigWave()
    {
        cameraShake.Shake(0.35f, 0.2f);
        if (CameraDirector.Instance != null) CameraDirector.Instance.Kick(5f);
        sfx.Play(boom);
        if (Banner != null) Banner.ShowMessage("BIG WAVE!", "A swarm is coming! Fly through the golden Lucky Blooms!", true, true);
    }

    public BannerUI Banner { get; set; }   // set by BannerUI so prefabs can reach it

    // The Queen meter just filled up.
    public void QueenReady() => sfx.Play(queenReady);

    // Queen Bee re-bloomed a flower.
    public void Rebloomed(Vector3 position)
    {
        PopText(position, "Re-bloom!", queenColor);
        fx.Petals(position, new Color(1f, 0.55f, 0.85f));
    }

    public void Win() { sfx.Play(winJingle); Haptics.Medium(); }
    public void Lose() { sfx.Play(loseJingle); Haptics.Heavy(); }

    // Take a floating text from the pool and show it.
    private void PopText(Vector3 position, string message, Color color)
    {
        FloatingText text = textPool.Get();
        text.Show(position + Vector3.up * popHeight, message, color, textFacing, textPool.Release);
    }
}
