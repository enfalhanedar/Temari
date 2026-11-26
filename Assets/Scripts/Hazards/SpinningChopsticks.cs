using System;
using UnityEngine;

/// <summary>
/// Kendi ekseninde dönen çubuklar: Temari'yi savurur, hasar vermez.
///
/// Savrulma fiziksel momentum aktarımıdır:
/// 1. Çubuk kinematik Rigidbody ile MoveRotation'la döner; topu temel olarak fizik motoru iter
///    (çubuğun fizik materyali sekmesizdir, böylece fizik ve ek itme üst üste binmez).
/// 2. Temas anında çubuğun o noktadaki hızı v = ω × r ile bulunur (uç, merkezden hızlıdır).
/// 3. Çubuğun topa doğru göreceli çarpma hızına göre bir kez, sınırlı bir ek sekme eklenir:
///    sıyıran ya da yavaş temaslar neredeyse hiç itmez, uçtan hızlı ve dik çarpmalar güçlü savurur.
///    Duran çubuk ek itme vermez; sürekli temasta itme birikmez.
/// Ayarlar HazardSettings'teki "Çubuk çarpışması" bölümündedir.
/// Görsel model "Visual" alt objesindeki Blender FBX'idir; collider'lar _COL mesh'lerinden gelir.
/// Obje eğimli yüzeye yatırılabilir.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class SpinningChopsticks : MonoBehaviour
{
    [SerializeField] HazardSettings settings;
    [Tooltip("Bu chopstick'in dönüş hızı çarpanı. 1 = HazardSettings'teki hız, eksi = ters yön. " +
             "Haritadaki chopstick'leri birbirinden farklı yapmak için.")]
    [SerializeField] float speedMultiplier = 1f;
    [Tooltip("Test için: her çarpmada çubuk hızını, uzaklığı ve eklenen hızı Console'a yazar.")]
    [SerializeField] bool logImpacts;

    /// <summary>Temari'ye çarptığında çağrılır (ses ve efekt için).</summary>
    public event Action TemariHit;
    /// <summary>Ek itme uygulandığında, eklenen hızın büyüklüğüyle (m/s) çağrılır.</summary>
    public event Action<float> TemariLaunched;

    Rigidbody rb;
    float lastImpactTime = -999f;

    /// <summary>Dönüş hızı (derece/s), yönüyle birlikte.</summary>
    public HazardSettings Settings => settings;

    public float SpinSpeed =>settings == null ? 0f : settings.chopstickSpinSpeed * speedMultiplier;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        // Discrete: temas, top çubuğa gerçekten değdiğinde başlar. Speculative mod (Temari > Test Chopstick
        // Collisions ile ölçüldü) topu 4-17 cm uzaktan itip görünür boşluk bırakıyor; Discrete'te boşluk ~0.2 cm
        // ve oyundaki hızlarda top çubuğun içinden geçmiyor.
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
        if (settings == null) { Debug.LogError("SpinningChopsticks: Settings alanı boş.", this); return; }

        // Collider'lar FBX'ten gelir ve her import'ta yeniden oluşur: materyal burada, tek kaynaktan atanır.
        if (settings.chopstickMaterial != null)
            foreach (Collider c in GetComponentsInChildren<Collider>(true)) c.sharedMaterial = settings.chopstickMaterial;
        else
            Debug.LogWarning("SpinningChopsticks: HazardSettings'te Chopstick Material boş; collider'lar varsayılan " +
                             "sürtünmeyle çalışır ve top çubuğa tırmanabilir.", this);
    }

    void FixedUpdate()
    {
        if (settings == null) return;
        // MoveRotation sayesinde fizik motoru çubuğun açısal hızını bilir ve temasları buna göre çözer.
        float angle = SpinSpeed * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, angle, 0f));
    }

    /// <summary>Çubuğun dünya konumundaki bir noktada sahip olduğu hız: v = ω × r.</summary>
    public Vector3 PointVelocity(Vector3 worldPoint)
    {
        Vector3 axis = transform.up;
        Vector3 r = Vector3.ProjectOnPlane(worldPoint - transform.position, axis);
        Vector3 omega = axis * (SpinSpeed * Mathf.Deg2Rad);
        return Vector3.Cross(omega, r);
    }

    void OnCollisionEnter(Collision collision)
    {
        TemariController temari = collision.collider.GetComponentInParent<TemariController>();
        if (temari == null) return;
        TemariHit?.Invoke();

        if (settings == null || collision.contactCount == 0) return;
        if (Time.time - lastImpactTime < settings.chopstickContactCooldown) return;

        // Temas noktası ve çarpışma yönü (temas noktasından topun merkezine, dönme düzleminde).
        Vector3 contact = Vector3.zero;
        for (int i = 0; i < collision.contactCount; i++) contact += collision.GetContact(i).point;
        contact /= collision.contactCount;

        Vector3 axis = transform.up;
        Vector3 stickVelocity = PointVelocity(contact);
        float stickSpeed = stickVelocity.magnitude;
        if (stickSpeed < settings.chopstickMinStickSpeed) return; // duran çubuk ya da eksene çok yakın temas

        Vector3 normal = Vector3.ProjectOnPlane(temari.transform.position - contact, axis);
        normal = normal.sqrMagnitude > 0.0001f ? normal.normalized : stickVelocity / stickSpeed;

        // Göreceli çarpma hızı: çubuğun topa doğru, topun kaçış hızından ne kadar hızlı geldiği.
        // Topun hızı çarpışma çözülmeden önceki hızdır.
        float impact = Vector3.Dot(stickVelocity - temari.PreStepVelocity, normal);
        if (impact < settings.chopstickMinImpactSpeed) return; // sıyırma ya da top zaten uzaklaşıyor

        // Hedef: top, çarpma yönünde çubuğun hızına ek olarak esneklik kadar sekerek ayrılsın.
        float distance = Vector3.ProjectOnPlane(contact - transform.position, axis).magnitude;
        float tip = Mathf.Lerp(1f, settings.chopstickTipBonus, Mathf.Clamp01(distance / settings.chopstickTipDistance));
        float targetSpeed = (Vector3.Dot(stickVelocity, normal) + settings.chopstickRestitution * impact) * tip;

        // Fizik motoru temel itmeyi zaten yaptı: yalnızca eksik kalan kısım eklenir, asla fazlası.
        float current = Vector3.Dot(temari.CurrentVelocity, normal);
        float extra = Mathf.Clamp(targetSpeed - current, 0f, settings.chopstickMaxExtraSpeed);
        if (extra < 0.05f) return;

        // Yalnızca temas yönünde (yatay) itilir; yukarı fırlatma yok.
        Vector3 delta = normal * extra;
        float strength01 = settings.chopstickMaxExtraSpeed > 0f ? extra / settings.chopstickMaxExtraSpeed : 0f;
        temari.ApplyImpact(delta, settings.chopstickMaxBrakeFree * strength01);
        lastImpactTime = Time.time;
        TemariLaunched?.Invoke(extra);

        if (logImpacts)
            Debug.Log($"{name}: çubuk hızı {stickSpeed:0.0} m/s (eksene {distance:0.00} m), çarpma {impact:0.0} m/s, " +
                      $"eklenen {extra:0.0} m/s, top şimdi {temari.CurrentVelocity.magnitude:0.0} m/s", this);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        // Dönme ekseni ve dönüş yönü
        Gizmos.color = new Color(0.9f, 0.3f, 0.4f);
        Gizmos.DrawLine(transform.position, transform.position + transform.up * 1.5f);
        Vector3 r = transform.right * 2f;
        Vector3 p = transform.position + transform.up * 0.5f + r;
        Gizmos.DrawLine(p, p + PointVelocity(p).normalized * 0.8f);
    }
#endif
}
