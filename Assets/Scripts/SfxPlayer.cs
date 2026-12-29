using UnityEngine;

/// <summary>
/// Plays short one-shot sound effects. Put on one GameObject with an AudioSource,
/// assign the clips, and call the Play* methods from anywhere via SfxPlayer.Instance.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class SfxPlayer : MonoBehaviour
{
    public static SfxPlayer Instance { get; private set; }

    [Tooltip("Played when an egg is picked up.")]
    public AudioClip pickup;
    [Tooltip("Played when two eggs swap on drop.")]
    public AudioClip swap;
    [Tooltip("Played when a round is solved.")]
    public AudioClip win;
    [Tooltip("Played when a wrong swap lowers the correct count.")]
    public AudioClip fail;

    [Range(0f, 1f)] public float volume = 0.8f;

    private AudioSource _src;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        _src = GetComponent<AudioSource>();
        _src.playOnAwake = false;
        _src.spatialBlend = 0f;
    }

    public void PlayPickup() => Play(pickup);
    public void PlaySwap()   => Play(swap);
    public void PlayWin()    => Play(win);
    public void PlayFail()   => Play(fail);

    private void Play(AudioClip clip)
    {
        if (clip != null) _src.PlayOneShot(clip, volume);
    }
}
