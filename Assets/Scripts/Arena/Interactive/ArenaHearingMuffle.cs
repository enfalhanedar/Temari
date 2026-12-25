using UnityEngine;

/// <summary>
/// SE417 arenası: Dokukinoko'ya değince geçici, hafif sağırlaşma. Bütün sesler kısılır ve boğuklaşır, sonra yavaşça açılır.
/// AudioListener objesine ilk temasta eklenir. Ana ses ayarına (AudioListener.volume) dokunmaz; kısma kendi filtresindedir.
/// Oyun durunca (pause, sonuç ekranı) etki kalkar, menü sesleri normal duyulur. Değerler ArenaInteractivePropSettings'tedir.
///
/// Bileşen sahne boyunca AÇIK kalır: AudioListener üzerindeki bir OnAudioFilterRead bileşeni kapatılınca Unity son ses
/// tamponunu durmadan tekrarlar (cızırtı). Etki yokken ses olduğu gibi geçirilir.
/// </summary>
[RequireComponent(typeof(AudioListener))]
public class ArenaHearingMuffle : MonoBehaviour
{
    const float OpenCutoff = 20000f;
    const float PauseReleaseSeconds = 0.1f;
    const int MaxChannels = 8;

    static ArenaHearingMuffle instance;

    ArenaInteractivePropSettings settings;
    float holdUntil;
    float amount;
    int sampleRate;

    // Ses iş parçacığına giden hedefler.
    volatile float targetGain = 1f, targetWet = 0f, targetCoefficient = 1f;
    // Yalnız ses iş parçacığı kullanır.
    float gain = 1f, wet, coefficient = 1f;
    readonly float[] low1 = new float[MaxChannels], low2 = new float[MaxChannels];

    /// <summary>Etkinin gücü (0: normal, 1: tam sağırlaşma).</summary>
    public float Amount => amount;

    /// <summary>Sağırlaşmayı başlatır ya da süresini yeniler.</summary>
    public static void Trigger(ArenaInteractivePropSettings s)
    {
        if (instance == null)
        {
            var listener = FindObjectOfType<AudioListener>();
            if (listener == null) return;
            instance = listener.gameObject.AddComponent<ArenaHearingMuffle>();
        }
        instance.settings = s;
        instance.holdUntil = Time.time + s.muffleHold;
    }

    void Awake() => sampleRate = AudioSettings.outputSampleRate;

    void Update()
    {
        if (settings == null) return;
        bool paused = Time.timeScale <= 0f;
        if (paused) holdUntil = float.NegativeInfinity;
        bool held = Time.time < holdUntil;
        if (!held && amount <= 0f) return;

        float seconds = paused ? PauseReleaseSeconds : held ? settings.muffleFade.x : settings.muffleFade.y;
        amount = Mathf.MoveTowards(amount, held ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds));

        float k = Mathf.SmoothStep(0f, 1f, amount);
        float cutoff = OpenCutoff * Mathf.Pow(settings.muffleCutoff / OpenCutoff, k);   // kulak logaritmik duyar
        targetCoefficient = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Mathf.Max(1, sampleRate));
        targetGain = Mathf.Lerp(1f, settings.muffleVolume, k);
        targetWet = Mathf.Clamp01(k * 5f);       // filtre açıkken neredeyse saydam; geçiş duyulmaz
    }

    /// <summary>İki kademeli alçak geçiren filtre + kısma. Etki yokken veriye dokunmaz.</summary>
    void OnAudioFilterRead(float[] data, int channels)
    {
        float toGain = targetGain, toWet = targetWet, toCoefficient = targetCoefficient;
        int used = Mathf.Min(channels, MaxChannels);
        if (toWet <= 0f && wet <= 0f)
        {
            gain = 1f;
            coefficient = toCoefficient;
            for (int c = 0; c < used; c++) low1[c] = low2[c] = 0f;
            return;
        }

        int frames = data.Length / channels;
        for (int f = 0; f < frames; f++)
        {
            float t = (f + 1f) / frames;
            float g = gain + (toGain - gain) * t;
            float w = wet + (toWet - wet) * t;
            float a = coefficient + (toCoefficient - coefficient) * t;
            for (int c = 0; c < used; c++)
            {
                int i = f * channels + c;
                float x = data[i];
                low1[c] += a * (x - low1[c]);
                low2[c] += a * (low1[c] - low2[c]);
                data[i] = (x + (low2[c] - x) * w) * g;
            }
        }
        gain = toGain;
        wet = toWet;
        coefficient = toCoefficient;
    }
}
