using UnityEngine;

/// <summary>
/// Persistent audio hub (one instance, survives scene loads). Plays one-shot sound effects and
/// the looping engine sound. If a scene has no AudioManager, one is created automatically from
/// Resources/AudioManager (or an empty fallback so nothing crashes).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public const string VolumeKey = "MasterVolume";

    private static AudioManager instance;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<AudioManager>();
                if (instance == null)
                {
                    AudioManager prefab = Resources.Load<AudioManager>("AudioManager");
                    instance = prefab != null ? Instantiate(prefab) : new GameObject("AudioManager").AddComponent<AudioManager>();
                }
            }
            return instance;
        }
    }

    [Header("Sound effects")]
    public AudioClip engineLoop;
    public AudioClip collision;
    public AudioClip coin;
    public AudioClip nitro;
    public AudioClip button;
    public AudioClip victory;
    public AudioClip gameOver;
    public AudioClip countdownBeep;
    public AudioClip countdownGo;

    private AudioSource sfxSource;
    private AudioSource engineSource;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        engineSource = gameObject.AddComponent<AudioSource>();
        engineSource.playOnAwake = false;
        engineSource.loop = true;
        engineSource.clip = engineLoop;
        engineSource.volume = 0.3f;

        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
    }

    // ---------- One-shot effects ----------
    private void Play(AudioClip clip, float volume = 1f)
    {
        if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, volume);
    }

    public void PlayCollision(float volume = 1f) { Play(collision, Mathf.Clamp01(volume)); }
    public void PlayCoin() { Play(coin, 0.8f); }
    public void PlayNitro() { Play(nitro, 0.9f); }
    public void PlayButton() { Play(button, 0.8f); }
    public void PlayVictory() { Play(victory); }
    public void PlayGameOver() { Play(gameOver); }
    public void PlayCountdown(bool go) { Play(go ? countdownGo : countdownBeep); }

    // ---------- Engine loop ----------
    public void StartEngine()
    {
        if (engineSource != null && engineSource.clip != null && !engineSource.isPlaying) engineSource.Play();
    }

    public void StopEngine()
    {
        if (engineSource != null) engineSource.Stop();
    }

    /// <summary>Pitch and volume follow the car speed (0..1).</summary>
    public void SetEngine(float speed01, bool boosting)
    {
        if (engineSource == null) return;
        engineSource.pitch = Mathf.Lerp(0.7f, 1.8f, speed01) * (boosting ? 1.2f : 1f);
        engineSource.volume = Mathf.Lerp(0.2f, 0.45f, speed01);
    }

    /// <summary>Stops the engine without creating a new AudioManager (safe to call from OnDestroy).</summary>
    public static void StopEngineIfExists()
    {
        if (instance != null) instance.StopEngine();
    }

    public static void SetMasterVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
    }
}
