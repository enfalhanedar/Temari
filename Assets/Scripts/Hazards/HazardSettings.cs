using UnityEngine;

/// <summary>
/// Wasabi ve dönen çubukların ayarları.
/// Oluşturmak için: Project'te sağ tık > Create > Temari > Hazard Settings
/// </summary>
[CreateAssetMenu(fileName = "HazardSettings", menuName = "Temari/Hazard Settings")]
public class HazardSettings : ScriptableObject
{
    [Header("Wasabi")]
    [Tooltip("Temasta giden kalp. GDD: 1")]
    public int wasabiDamage = 1;
    [Tooltip("Yatay savurma hızı (m/s).")]
    public float wasabiKnockback = 6f;
    [Tooltip("Yukarı savurma hızı (m/s).")]
    public float wasabiKnockbackUp = 3f;
    [Tooltip("Temastan sonraki hız çarpanı. GDD: 0.5")]
    [Range(0f, 1f)] public float wasabiSlowMultiplier = 0.5f;
    [Tooltip("Yavaşlama süresi (s). GDD: 2")]
    public float wasabiSlowSeconds = 2f;

    [Header("Dönen çubuklar")]
    [Tooltip("Dönüş hızı (derece/s). Eksi değer ters yöne döndürür. Çubuğun bir noktasındaki hız = " +
             "açısal hız x o noktanın eksene uzaklığı; uç, merkezden daha hızlıdır.")]
    public float chopstickSpinSpeed = 120f;

    [Header("Çubuk çarpışması (fiziksel momentum aktarımı)")]
    [Tooltip("Çubuk collider'larına uygulanan fizik materyali: sürtünmesiz ve sekmesiz olmalı. Sürtünme olursa " +
             "yuvarlanan top çubuğa tırmanıp yukarı fırlar; sekmeyi aşağıdaki esneklik ayarı yönetir.")]
    public PhysicMaterial chopstickMaterial;
    [Tooltip("Esneklik. Temel itmeyi fizik motoru yapar (sekmesiz); bu değer kadar ek sekme eklenir. " +
             "0 = top yalnızca çubuğun hızıyla itilir, 1 = tam esnek sekme.")]
    [Range(0f, 1.5f)] public float chopstickRestitution = 0.6f;
    [Tooltip("Uçtan alınan darbenin ek çarpanı. 1 = yalnızca fizik (uç zaten daha hızlı), 1.3 = uç %30 daha güçlü.")]
    [Range(1f, 2f)] public float chopstickTipBonus = 1.2f;
    [Tooltip("Uç bonusunun tam uygulandığı, dönme eksenine uzaklık (m).")]
    [Min(0.1f)] public float chopstickTipDistance = 2.5f;
    [Tooltip("Temas noktasındaki çubuk hızı bunun altındaysa ek itme yok (m/s). Duran çubuk fırlatmaz.")]
    [Min(0f)] public float chopstickMinStickSpeed = 0.3f;
    [Tooltip("Göreceli çarpma hızı bunun altındaysa ek itme yok (m/s). Sıyıran temaslar yalnızca fizikle itilir.")]
    [Min(0f)] public float chopstickMinImpactSpeed = 0.5f;
    [Tooltip("Tek bir çarpmanın ekleyebileceği en büyük hız (m/s).")]
    [Min(0f)] public float chopstickMaxExtraSpeed = 9f;
    [Tooltip("En güçlü çarpmadan sonra frensiz geçen süre (s). Zayıf çarpmalarda orantılı olarak kısalır.")]
    [Min(0f)] public float chopstickMaxBrakeFree = 0.6f;
    [Tooltip("Aynı topa iki ek itme arasındaki en kısa süre (s). Temas titreşiminde tekrar itmeyi önler.")]
    [Min(0f)] public float chopstickContactCooldown = 0.2f;
}