using UnityEngine;
using UnityEngine.Audio;

// The sound of the battle, driven by what is happening:
// - Swarm buzz: louder and higher the more bees are flying, so 300 bees sound like a swarm.
// - War drums: a drum layer fades in over the music when things get intense (a big swarm of wasps,
//   the angry nest, the Empress, stage 2) and fades out again when it calms down.
// - Heartbeat: when the hive is low (faster when it is nearly gone).
// - Positional: the nest rumbles from where it stands (angrier as it loses health), and the hive hums
//   where it stands. Both are 3D sounds heard from the camera.
// Everything fades out when the run is not being played (ready, paused, won, lost).
public class BattleAudio : MonoBehaviour
{
    [Header("Clips")]
    [SerializeField] private AudioClip swarmBuzz;
    [SerializeField] private AudioClip warDrums;
    [SerializeField] private AudioClip heartbeatSlow;
    [SerializeField] private AudioClip heartbeatFast;
    [SerializeField] private AudioClip nestRumble;

    [Header("Scene")]
    [SerializeField] private BeeSpawner bees;
    [SerializeField] private WaspSpawner wasps;
    [SerializeField] private BaseHealth hive;
    [SerializeField] private BaseHealth nest;
    [SerializeField] private Transform hiveTransform;
    [SerializeField] private Transform nestTransform;
    [SerializeField] private AudioMixerGroup sfxGroup;
    [SerializeField] private AudioMixerGroup musicGroup;

    [Header("Tuning")]
    [SerializeField] private float swarmMaxVolume = 0.45f;
    [SerializeField] private float swarmFullAt = 300f;       // bees for the loudest buzz
    [SerializeField] private float drumsVolume = 0.55f;
    [SerializeField] private int intenseWasps = 18;          // this many wasps on the lane = intense
    [SerializeField] private float lowHive = 0.3f, criticalHive = 0.15f;

    private AudioSource swarm, drums, heart, rumble, hum;

    private void Awake()
    {
        swarm = Loop("Swarm", swarmBuzz, sfxGroup, transform, 0f);
        drums = Loop("WarDrums", warDrums, musicGroup, transform, 0f);
        heart = Loop("Heartbeat", heartbeatSlow, sfxGroup, transform, 0f);
        rumble = Loop("NestRumble", nestRumble, sfxGroup, nestTransform, 1f);
        hum = Loop("HiveHum", swarmBuzz, sfxGroup, hiveTransform, 1f);
        hum.pitch = 0.55f;   // the same buzz, slowed down: a deep hum
        var low = hum.gameObject.AddComponent<AudioLowPassFilter>(); low.cutoffFrequency = 900f;
    }

    // One looping source. blend3D 1 = positioned in the world (heard from the camera), 0 = flat.
    private static AudioSource Loop(string name, AudioClip clip, AudioMixerGroup group, Transform parent, float blend3D)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<AudioSource>();
        s.clip = clip; s.loop = true; s.playOnAwake = false; s.volume = 0f; s.outputAudioMixerGroup = group;
        s.spatialBlend = blend3D; s.dopplerLevel = 0f;
        s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 15f; s.maxDistance = 90f;
        if (clip != null) { s.time = Random.Range(0f, clip.length * 0.9f); s.Play(); }
        return s;
    }

    private void Update()
    {
        var game = GameManager.Instance;
        bool playing = game != null && game.State == GameState.Playing;
        float dt = Time.unscaledDeltaTime;

        // Swarm: volume and pitch follow the number of bees in the air.
        float swarmAmount = playing ? Mathf.Sqrt(Mathf.Clamp01(bees.ActiveCount / swarmFullAt)) : 0f;
        Fade(swarm, swarmAmount * swarmMaxVolume, dt * 2f);
        swarm.pitch = Mathf.Lerp(0.9f, 1.15f, swarmAmount);

        // Drums: intense moments.
        bool intense = playing && (wasps.ActiveCount >= intenseWasps || EmpressBoss.Current != null || game.Stage == 2 && game.Level.twoStages);
        Fade(drums, intense ? drumsVolume : 0f, dt * (intense ? 0.8f : 0.4f));

        // Heartbeat: low hive health.
        float hiveLeft = hive.MaxHealth > 0 ? (float)hive.CurrentHealth / hive.MaxHealth : 1f;
        bool low = playing && hive.CurrentHealth > 0 && hiveLeft <= lowHive;
        AudioClip beat = hiveLeft <= criticalHive ? heartbeatFast : heartbeatSlow;
        if (low && heart.clip != beat) { heart.clip = beat; heart.Play(); }
        Fade(heart, low ? 0.8f : 0f, dt * 3f);

        // Nest rumble: angrier (louder, a little higher) the more it is hurt. Hive hum: steady.
        float nestHurt = nest.MaxHealth > 0 ? 1f - (float)nest.CurrentHealth / nest.MaxHealth : 0f;
        Fade(rumble, playing ? Mathf.Lerp(0.35f, 0.8f, nestHurt) : 0f, dt);
        rumble.pitch = Mathf.Lerp(0.85f, 1.1f, nestHurt);
        Fade(hum, playing ? 0.35f : 0.12f, dt);
    }

    private static void Fade(AudioSource s, float target, float step)
    {
        if (s == null) return;
        s.volume = Mathf.MoveTowards(s.volume, target, step);
    }
}
