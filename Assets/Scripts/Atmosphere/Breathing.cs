using UnityEngine;

/// <summary>
/// Uyuyan kedinin nefesi: gövde yumuşak bir ritimle hafifçe şişip iner (genişlik ve yükseklik, uzunluk sabit).
/// Pivot Blender'da karnın değdiği noktadadır; kedi yattığı yerden kopmaz.
/// Oyun duraklayınca durur. Kedi objesine eklenir (Temari > Kitchen > Build Level).
/// </summary>
public class Breathing : MonoBehaviour
{
    [SerializeField] AmbienceSettings settings;

    Vector3 baseScale;
    float phase;

    void Awake()
    {
        baseScale = transform.localScale;
        phase = Random.value;
    }

    void Update()
    {
        if (settings == null) return;
        phase += Time.deltaTime / settings.breathPeriod;
        // Nefes alma kısa, verme uzun: sinüs yerine yumuşatılmış asimetrik eğri.
        float t = Mathf.Repeat(phase, 1f);
        float k = t < 0.4f ? Mathf.SmoothStep(0f, 1f, t / 0.4f) : Mathf.SmoothStep(1f, 0f, (t - 0.4f) / 0.6f);
        float a = settings.breathAmount * k;
        transform.localScale = Vector3.Scale(baseScale, new Vector3(1f + a * 0.6f, 1f + a, 1f + a * 0.2f));
    }

    void OnDisable() => transform.localScale = baseScale;
}
