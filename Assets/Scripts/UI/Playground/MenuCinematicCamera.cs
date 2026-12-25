using UnityEngine;

/// <summary>
/// Menü oyun alanının kamerası: başlangıç kadrajı çevresinde sürekli, çok yavaş süzülür ve bakış noktasını izler.
/// Farklı süreli yumuşak dalgalar tekrar hissini gizler; imleç çok hafif bir paralaks ekler.
/// </summary>
public class MenuCinematicCamera : MonoBehaviour
{
    [SerializeField] MenuPlaygroundSettings settings;
    [Tooltip("Bakılan nokta (dünya).")]
    [SerializeField] Vector3 target = new Vector3(0f, 1.6f, 1f);

    [Tooltip("Alan derinliği (PostProcessVolume): düşük grafik kalitesinde kapanır.")]
    [SerializeField] Behaviour depthOfField;

    Vector3 home, right, forward;
    Vector2 parallax;

    void Awake()
    {
        home = transform.position;
        forward = target - home;
        forward.y = 0f;
        forward.Normalize();
        right = Vector3.Cross(Vector3.up, forward);
        if (settings == null) { Debug.LogError("MenuCinematicCamera: Settings alanı boş.", this); enabled = false; }
    }

    void LateUpdate()
    {
        if (depthOfField != null)
        {
            bool on = QualitySettings.GetQualityLevel() >= settings.depthOfFieldMinQuality;
            if (depthOfField.enabled != on) depthOfField.enabled = on;
        }
        float t = Time.time * Mathf.PI * 2f;
        Vector3 a = settings.cameraDrift, sec = settings.cameraDriftSeconds;
        float x = Mathf.Sin(t / sec.x) * a.x, y = Mathf.Sin(t / sec.y) * a.y, z = Mathf.Sin(t / sec.z) * a.z;

        Vector2 p = Vector2.zero;
        if (MenuPlayground.TryGetPointer(out Vector2 screen))
            p = new Vector2(screen.x / Screen.width - 0.5f, screen.y / Screen.height - 0.5f) * settings.cameraPointerParallax;
        parallax = Vector2.Lerp(parallax, p, 1f - Mathf.Exp(-2f * Time.deltaTime));

        Vector3 drift = right * (x + parallax.x) + Vector3.up * (y + parallax.y) + forward * z;
        transform.position = home + drift;
        transform.rotation = Quaternion.LookRotation(target + right * (x * settings.cameraTargetFollow) - transform.position);
    }
}
