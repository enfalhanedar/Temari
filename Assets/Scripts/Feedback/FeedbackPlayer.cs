using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ses ve efektleri çalan tek nokta (her sahnede bir tane). Oyun kodu bunu çağırmaz: olayları dinleyen
/// Feedback bileşenleri (TemariFeedback, GameFeedback...) "şu cue'yu şurada çal" der.
/// - Sesler hazır bekleyen bir kaynak havuzundan çalınır; havuz doluysa en eski ses kesilir.
/// - Her cue için en kısa tekrar süresi uygulanır; perde her çalışta biraz değişir.
/// - Sesler oyun duraklatılınca da (Time.timeScale = 0) çalmaya devam eder: kazanma/kaybetme sesleri için.
/// </summary>
public class FeedbackPlayer : MonoBehaviour
{
    public static FeedbackPlayer Instance { get; private set; }

    [SerializeField] FeedbackSettings settings;

    public FeedbackSettings Settings => settings;

    readonly List<AudioSource> voices = new List<AudioSource>();
    readonly Dictionary<FeedbackCue, float> lastPlayed = new Dictionary<FeedbackCue, float>();
    readonly List<float> voiceVolumes = new List<float>();
    int nextVoice;

    // Kısma: cue.duck > 0 olan bir ses çalarken öteki sesler ve döngüler geçici olarak kısılır.
    AudioSource duckVoice;
    float duckLevel = 1f, duckUntil = float.NegativeInfinity;

    /// <summary>Şu anki kısma çarpanı (1: kısma yok). Ortam sesleri de bunu uygular.</summary>
    public static float DuckGain { get; private set; } = 1f;

    void Awake()
    {
        if (Instance != null && Instance != this) { Debug.LogWarning("Sahnede birden fazla FeedbackPlayer var.", this); return; }
        Instance = this;
        if (settings == null) { Debug.LogError("FeedbackPlayer: Settings alanı boş.", this); return; }
        for (int i = 0; i < settings.voices; i++)
        {
            var go = new GameObject($"Voice {i}");
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = settings.spatialDistance.x;
            source.maxDistance = settings.spatialDistance.y;
            voices.Add(source);
            voiceVolumes.Add(0f);
        }
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        DuckGain = 1f;
    }

    void Update()
    {
        if (DuckGain >= 1f && Time.unscaledTime >= duckUntil) return;
        if (Time.unscaledTime < duckUntil) DuckGain = Mathf.MoveTowards(DuckGain, duckLevel, Time.unscaledDeltaTime / 0.05f);
        else DuckGain = Mathf.MoveTowards(DuckGain, 1f, Time.unscaledDeltaTime / Mathf.Max(0.01f, settings.duckTiming.y));
        for (int i = 0; i < voices.Count; i++)
            if (voices[i] != duckVoice && voices[i].isPlaying) voices[i].volume = voiceVolumes[i] * DuckGain;
    }

    /// <summary>Sahnede FeedbackPlayer varsa cue'yu çalar; yoksa hiçbir şey yapmaz.</summary>
    public static void Play(FeedbackCue cue, Vector3 position, float intensity = 1f)
    {
        if (Instance != null) Instance.PlayCue(cue, position, intensity);
    }

    /// <summary>Cue'nun sesini ve efektini verilen noktada çalar. intensity (0-1) ses düzeyini ölçekler.</summary>
    public void PlayCue(FeedbackCue cue, Vector3 position, float intensity = 1f)
    {
        if (cue == null || settings == null) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(cue, out float last) && now - last < cue.minInterval) return;
        lastPlayed[cue] = now;

        if (cue.clips != null && cue.clips.Length > 0 && voices.Count > 0)
        {
            AudioClip clip = cue.clips[Random.Range(0, cue.clips.Length)];
            if (clip != null)
            {
                AudioSource source = TakeVoice();
                source.transform.position = position;
                source.spatialBlend = cue.spatial ? 1f : 0f;
                source.pitch = Random.Range(cue.pitch.x, cue.pitch.y);
                float volume = cue.volume * Mathf.Clamp01(intensity) * settings.sfxVolume;
                voiceVolumes[voices.IndexOf(source)] = volume;
                if (cue.duck > 0f)
                {
                    duckVoice = source;
                    duckLevel = 1f - cue.duck;
                    duckUntil = now + settings.duckTiming.x;
                }
                else if (source == duckVoice) duckVoice = null;   // kaynak yeniden kullanıldı
                source.volume = source == duckVoice ? volume : volume * DuckGain;
                source.clip = clip;
                source.Play();
            }
        }

        if (cue.effect != null)
        {
            GameObject fx = Instantiate(cue.effect, position, cue.effect.transform.rotation);
            Destroy(fx, cue.effectLifetime);
        }
    }

    /// <summary>
    /// Sürekli ses için verilen objeye bağlı bir kaynak oluşturur (ör. yuvarlanma). Ses düzeyi ve perdeyi
    /// sahibi UpdateLoop ile her kare ayarlar. Klip yoksa null döner.
    /// </summary>
    public AudioSource CreateLoop(LoopCue cue, Transform owner)
    {
        if (cue == null || cue.clip == null || settings == null) return null;
        var source = owner.gameObject.AddComponent<AudioSource>();
        source.clip = cue.clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 1f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = settings.spatialDistance.x;
        source.maxDistance = settings.spatialDistance.y;
        source.volume = 0f;
        source.Play();
        return source;
    }

    /// <summary>Sürekli sesin düzeyini ve perdesini hıza göre ayarlar (speed01: 0 = durgun, 1 = tam hız).</summary>
    public void UpdateLoop(AudioSource source, LoopCue cue, float speed01)
    {
        if (source == null || cue == null) return;
        float t = Mathf.Clamp01(speed01);
        source.volume = Mathf.Lerp(cue.volume.x, cue.volume.y, t) * settings.sfxVolume * DuckGain;
        source.pitch = Mathf.Lerp(cue.pitch.x, cue.pitch.y, t);
    }

    AudioSource TakeVoice()
    {
        foreach (AudioSource v in voices)
            if (!v.isPlaying) return v;
        AudioSource oldest = voices[nextVoice];          // hepsi çalıyorsa sırayla en eskisini kes
        nextVoice = (nextVoice + 1) % voices.Count;
        return oldest;
    }
}
