using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("BGM")]
    public AudioClip bgmClip;
    [Range(0f, 1f)] public float bgmVolume = 0.4f;

    [Header("SFX")]
    public AudioClip sfxPlayerAttack;
    public AudioClip sfxPlayerSkill;
    public AudioClip sfxPlayerHurt;
    public AudioClip sfxPlayerDie;
    public AudioClip sfxEnemyHurt;
    public AudioClip sfxEnemyDie;
    public AudioClip sfxPickup;

    [Header("Extra SFX")]
    public AudioClip sfxCritHit;
    public AudioClip sfxLevelUp;
    public AudioClip sfxKillStreak;
    public AudioClip sfxEnemySpawn;
    public AudioClip sfxExplosion;

    private AudioSource bgmSource;
    private AudioSource sfxSource;
    private AudioSource pitchedSource;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;

        bgmSource             = gameObject.AddComponent<AudioSource>();
        bgmSource.loop        = true;
        bgmSource.volume      = bgmVolume;
        bgmSource.playOnAwake = false;

        sfxSource             = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        pitchedSource             = gameObject.AddComponent<AudioSource>();
        pitchedSource.playOnAwake = false;
    }

    void Start()
    {
        AudioListener.volume = PlayerPrefs.GetInt("BGMMuted", 0) == 1 ? 0f : 1f;
        if (bgmClip != null)
        {
            bgmSource.clip = bgmClip;
            bgmSource.Play();
        }
    }

    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        sfxSource.PlayOneShot(clip, volume);
    }

    void PlayPitched(AudioClip clip, float volume, float pitchMin, float pitchMax)
    {
        if (clip == null) return;
        pitchedSource.pitch = Random.Range(pitchMin, pitchMax);
        pitchedSource.PlayOneShot(clip, volume);
    }

    public void PlayPlayerAttack() => PlaySFX(sfxPlayerAttack);
    public void PlayPlayerSkill()  => PlaySFX(sfxPlayerSkill,  0.9f);
    public void PlayPlayerHurt()   => PlayPitched(sfxPlayerHurt,  1.0f, 0.88f, 1.12f);
    public void PlayPlayerDie()    => PlaySFX(sfxPlayerDie);
    public void PlayEnemyHurt()    => PlayPitched(sfxEnemyHurt,   0.8f, 0.80f, 1.20f);
    public void PlayEnemyDie()     => PlayPitched(sfxEnemyDie,    0.9f, 0.85f, 1.10f);
    public void PlayPickup()       => PlaySFX(sfxPickup,       0.9f);
    public void PlayCritHit()      => PlayPitched(sfxCritHit,    1.0f, 0.95f, 1.05f);
    public void PlayLevelUp()      => PlaySFX(sfxLevelUp,      1.0f);
    public void PlayKillStreak()   => PlaySFX(sfxKillStreak,   0.9f);
    public void PlayEnemySpawn()   => PlaySFX(sfxEnemySpawn,   0.6f);
    public void PlayExplosion()    => PlayPitched(sfxExplosion ?? sfxPlayerSkill, 1.1f, 0.75f, 0.95f);
}
