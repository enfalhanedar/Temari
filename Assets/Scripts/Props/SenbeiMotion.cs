using UnityEngine;

/// <summary>
/// Senbei'yi geçiş yönüne dik, sinüs eğrisiyle sağa sola kaydırır.
/// - BreakableSenbei ile aynı objeye (GP_Senbei_XX_COL) eklenir. Görsel, kırık parçalar ve kırıntılar
///   BreakableSenbei tarafından bu kaymaya göre taşınır.
/// - Collider kinematik Rigidbody ile ışınlanarak taşınır (temas hızı yok, topa itme vermez);
///   topu üstünde taşıma işini TemariController, IMovingGround üzerinden yapar.
/// - Kırılıp yeniden oluşurken de hareket sürer; senbei kaldığı fazdan devam eder.
/// - Süre fizik adımlarıyla ilerler; oyun duraklayınca durur.
/// </summary>
[DefaultExecutionOrder(-100)]   // topu taşıyan TemariController'dan önce
[RequireComponent(typeof(BreakableSenbei))]
public class SenbeiMotion : MonoBehaviour, IMovingGround
{
    [Tooltip("Kayma yönü (dünya, yatay). Senbei hattına dik olmalı.")]
    public Vector3 axis = Vector3.forward;
    [Tooltip("Merkezden her iki yana kayma (m).")]
    [Min(0f)] public float amplitude = 0.6f;
    [Tooltip("Bir tam gidiş-dönüş süresi (s). Küçüldükçe hızlanır.")]
    [Min(0.2f)] public float period = 3f;
    [Tooltip("Başlangıç fazı (0–1). Komşu senbei'ler farklı fazda kayar.")]
    [Range(0f, 1f)] public float phase;
    [Tooltip("Top basınca kırılana kadar geçen süre (s). 0 ise PropSettings.senbeiCrackTime kullanılır.")]
    [Min(0f)] public float crackTime;

    public Vector3 Offset { get; private set; }
    public Vector3 StepDelta { get; private set; }
    /// <summary>Anlık kayma hızı (m/s).</summary>
    public float Speed => amplitude * 2f * Mathf.PI / period;

    Rigidbody body;
    Vector3 origin;
    float time;

    void Awake()
    {
        origin = transform.position;
        if (!TryGetComponent(out body)) body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.interpolation = RigidbodyInterpolation.None;
    }

    // Start: BreakableSenbei Awake'te yerleşimi merkezden kaydettikten sonra başlangıç fazına geçilir.
    void Start()
    {
        Offset = Sample(0f);
        Place();
    }

    void FixedUpdate()
    {
        time += Time.fixedDeltaTime;
        Vector3 next = Sample(time);
        StepDelta = next - Offset;
        Offset = next;
        Place();
    }

    Vector3 Sample(float t)
    {
        Vector3 dir = new Vector3(axis.x, 0f, axis.z);
        if (dir.sqrMagnitude < 1e-6f) return Vector3.zero;
        return dir.normalized * (amplitude * Mathf.Sin(2f * Mathf.PI * (t / period + phase)));
    }

    // Işınlama: kinematik gövdeye konum atamak temasa hız vermez (sürtünmeyle topa itme olmaz).
    void Place()
    {
        body.position = origin + Offset;
        transform.position = origin + Offset;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 c = Application.isPlaying ? origin : transform.position;
        Vector3 dir = new Vector3(axis.x, 0f, axis.z).normalized * amplitude;
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawLine(c - dir, c + dir);
        Gizmos.DrawWireSphere(c - dir, 0.1f);
        Gizmos.DrawWireSphere(c + dir, 0.1f);
    }
}
