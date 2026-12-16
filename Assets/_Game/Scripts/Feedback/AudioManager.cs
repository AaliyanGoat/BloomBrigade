using UnityEngine;
using UnityEngine.Audio;

// Music and menu sounds, and the volume settings. Lives across scenes (DontDestroyOnLoad).
// Volumes go through an AudioMixer with two exposed parameters: MusicVolume and SfxVolume.
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioSource musicSource;   // output: Music group
    [SerializeField] private AudioSource uiSource;      // output: SFX group
    [SerializeField] private AudioSource ambienceSource; // output: Music group, so the music slider sets it too
    [SerializeField] private AudioClip ambience;         // birdsong loop under the music
    [SerializeField] private float ambienceVolume = 0.35f;
    [SerializeField] private AudioClip music;            // normal level music
    [SerializeField] private AudioClip menuMusic;        // calmer track for the menus
    [SerializeField] private float musicFadeTime = 0.6f;

    // The music files were mastered at very different loudness (the boss track was about 10 dB louder
    // than the meadow tracks). Each track gets its own volume so every level sounds equally loud.
    [System.Serializable] public class TrackVolume { public AudioClip clip; [Range(0f, 1f)] public float volume = 1f; }
    [SerializeField] private TrackVolume[] trackVolumes;

    private float VolumeFor(AudioClip clip)
    {
        if (trackVolumes != null)
            foreach (TrackVolume t in trackVolumes)
                if (t.clip == clip) return t.volume;
        return 1f;
    }

    private Coroutine musicFade;
    private Coroutine ambienceFade;
    [SerializeField] private AudioClip click;
    [SerializeField] private AudioClip buy;
    [SerializeField] private AudioClip error;
    [SerializeField] private AudioClip reward;

    private const string MusicParam = "MusicVolume";
    private const string SfxParam = "SfxVolume";

    // Keep only one AudioManager: the first one survives scene loads, later copies remove themselves.
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource.clip = menuMusic != null ? menuMusic : music;   // the game always starts in the menu
        musicSource.loop = true;
        musicSource.volume = VolumeFor(musicSource.clip);
        musicSource.Play();
        if (ambienceSource != null && ambience != null)
        {
            ambienceSource.clip = ambience;
            ambienceSource.loop = true;
            ambienceSource.volume = ambienceVolume;
            ambienceSource.Play();
        }
    }

    // Birdsong on or off (off on the night boss levels). Fades so it never cuts hard.
    public void SetAmbience(bool on)
    {
        if (ambienceSource == null) return;
        if (ambienceFade != null) StopCoroutine(ambienceFade);
        ambienceFade = StartCoroutine(FadeAmbience(on ? ambienceVolume : 0f));
    }

    private System.Collections.IEnumerator FadeAmbience(float target)
    {
        while (!Mathf.Approximately(ambienceSource.volume, target))
        {
            ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, target, Time.unscaledDeltaTime * 0.5f);
            yield return null;
        }
    }

    // Apply the saved volumes (the mixer can only be set after Awake).
    private void Start()
    {
        SetMusicVolume(SaveSystem.Data.musicVolume, false);
        SetSfxVolume(SaveSystem.Data.sfxVolume, false);
    }

    // Slider value 0..1 -> decibels. 0 becomes -80 dB (silent); 1 becomes 0 dB (full).
    private static float ToDecibels(float value) => value <= 0.0001f ? -80f : Mathf.Log10(value) * 20f;

    public void SetMusicVolume(float value, bool save = true)
    {
        mixer.SetFloat(MusicParam, ToDecibels(value));
        SaveSystem.Data.musicVolume = value;
        if (save) SaveSystem.Save();
    }

    public void SetSfxVolume(float value, bool save = true)
    {
        mixer.SetFloat(SfxParam, ToDecibels(value));
        SaveSystem.Data.sfxVolume = value;
        if (save) SaveSystem.Save();
    }

    // Switch the background music. null = the normal game music. Same clip = keep playing (no restart).
    public void PlayMusic(AudioClip clip)
    {
        AudioClip wanted = clip != null ? clip : music;
        if (musicSource.clip == wanted && musicSource.isPlaying) return;
        if (musicFade != null) StopCoroutine(musicFade);
        musicFade = StartCoroutine(CrossFade(wanted));
    }

    public void PlayMenuMusic() => PlayMusic(menuMusic != null ? menuMusic : music);

    // Old track fades out, new track starts and fades in (real time, so pause does not stop it).
    private System.Collections.IEnumerator CrossFade(AudioClip next)
    {
        float start = musicSource.volume;
        for (float t = 0f; t < musicFadeTime && musicSource.isPlaying; t += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(start, 0f, t / musicFadeTime);
            yield return null;
        }
        musicSource.clip = next;
        musicSource.Play();
        float target = VolumeFor(next);
        for (float t = 0f; t < musicFadeTime; t += Time.unscaledDeltaTime)
        {
            musicSource.volume = Mathf.Lerp(0f, target, t / musicFadeTime);
            yield return null;
        }
        musicSource.volume = target;
    }

    public void PlayClick() => Play(click);
    public void PlayBuy() => Play(buy);
    public void PlayError() => Play(error);
    public void PlayReward() => Play(reward);

    private void Play(AudioClip clip)
    {
        if (clip != null) uiSource.PlayOneShot(clip);
    }
}
