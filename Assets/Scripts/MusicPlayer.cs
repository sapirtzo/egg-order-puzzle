using System.Collections;
using UnityEngine;

/// <summary>
/// Looping background music with intensity tiers. Assign clips ordered calm -> energetic.
/// Call SetIntensity(level) when difficulty changes; it crossfades to the matching tier,
/// phase-aligned so the loop keeps its musical position. Survives scene loads and won't
/// double up. Mute affects only the music (use the global mute button for everything).
/// </summary>
public class MusicPlayer : MonoBehaviour
{
    public static MusicPlayer Instance { get; private set; }

    [Tooltip("Loops ordered from calm (0) to energetic (last). Same length/tempo/key.")]
    public AudioClip[] intensityClips;

    [Range(0f, 1f)] public float volume = 0.5f;
    [Tooltip("Fade-in when the music first starts.")]
    public float fadeInTime = 1.0f;
    [Tooltip("Crossfade time when switching intensity tiers.")]
    public float crossfadeTime = 1.2f;
    public bool persistAcrossScenes = true;

    private AudioSource _a, _b;
    private bool _useA = true;          // which source is currently active
    private int _currentTier = -1;
    private Coroutine _fade;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (persistAcrossScenes) DontDestroyOnLoad(gameObject);

        _a = gameObject.AddComponent<AudioSource>();
        _b = gameObject.AddComponent<AudioSource>();
        foreach (var s in new[] { _a, _b })
        {
            s.loop = true; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f;
        }
    }

    private void Start()
    {
        if (intensityClips != null && intensityClips.Length > 0)
            SetIntensity(0, fadeInTime);
    }

    /// <summary>Crossfade to the tier matching 'level' (clamped to the clip list).</summary>
    public void SetIntensity(int level, float fade = -1f)
    {
        if (intensityClips == null || intensityClips.Length == 0) return;
        int tier = Mathf.Clamp(level, 0, intensityClips.Length - 1);
        if (tier == _currentTier) return;
        if (fade < 0f) fade = crossfadeTime;

        AudioSource active = _useA ? _a : _b;
        AudioSource next = _useA ? _b : _a;

        next.clip = intensityClips[tier];
        next.volume = 0f;
        next.Play();
        // phase-align so the bar/beat position carries over (clips share length & SR)
        if (active.isPlaying && next.clip != null)
            next.timeSamples = Mathf.Min(active.timeSamples, next.clip.samples - 1);

        if (_fade != null) StopCoroutine(_fade);
        _fade = StartCoroutine(Crossfade(active, next, fade));

        _useA = !_useA;
        _currentTier = tier;
    }

    /// <summary>Set music volume (0-1) with an optional fade.</summary>
    public void SetVolume(float target, float fade = 0.2f)
    {
        volume = Mathf.Clamp01(target);
        AudioSource active = _useA ? _a : _b;
        if (_fade != null) StopCoroutine(_fade);
        _fade = StartCoroutine(FadeOne(active, volume, fade));
    }

    /// <summary>Mute/unmute just the music. Returns the new muted state.</summary>
    public bool ToggleMute()
    {
        bool m = !_a.mute;
        _a.mute = m; _b.mute = m;
        return m;
    }

    private IEnumerator Crossfade(AudioSource from, AudioSource to, float time)
    {
        float t = 0f, startFrom = from.volume;
        if (time <= 0f) { from.volume = 0f; to.volume = volume; from.Stop(); yield break; }
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            float k = t / time;
            from.volume = Mathf.Lerp(startFrom, 0f, k);
            to.volume = Mathf.Lerp(0f, volume, k);
            yield return null;
        }
        from.volume = 0f; to.volume = volume; from.Stop();
    }

    private IEnumerator FadeOne(AudioSource src, float target, float time)
    {
        float t = 0f, start = src.volume;
        if (time <= 0f) { src.volume = target; yield break; }
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            src.volume = Mathf.Lerp(start, target, t / time);
            yield return null;
        }
        src.volume = target;
    }
}
