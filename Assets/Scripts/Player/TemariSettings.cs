using UnityEngine;

/// <summary>
/// Temari'nin tüm hareket ayarları tek bir asset'te durur.
/// Değerler GDD slayt 9'daki başlangıç varsayımlarıdır; playtest sonrası
/// kodu açmadan Inspector'dan değiştirilebilir.
/// Oluşturmak için: Project penceresinde sağ tık > Create > Temari > Temari Settings
/// </summary>
[CreateAssetMenu(fileName = "TemariSettings", menuName = "Temari/Temari Settings")]
public class TemariSettings : ScriptableObject
{
    [Header("Yuvarlanma")]
    [Tooltip("Normal en yüksek hız (m/s). GDD: 5")]
    public float maxSpeed = 5f;
    [Tooltip("Hızlanma (m/s²). Büyüdükçe top daha çabuk tepki verir.")]
    public float acceleration = 20f;
    [Tooltip("Tuş bırakılınca yerdeki yavaşlama (m/s²).")]
    public float braking = 8f;
    [Tooltip("Havadayken kontrol oranı (0 = hiç, 1 = yerdeki kadar).")]
    [Range(0f, 1f)] public float airControl = 0.5f;

    [Header("Eğim ve momentum")]
    [Tooltip("Hız sınırının üstündeyken (iniş, savrulma) yerdeki yavaşlama (m/s²). Küçüldükçe momentum daha uzun korunur.")]
    public float overSpeedBraking = 2.5f;
    [Tooltip("Tuş bırakılınca uygulanan fren bu eğimde (derece) tamamen kalkar; top yokuştan kendiliğinden yuvarlanır. Düzde fren tam uygulanır.")]
    public float coastSlopeAngle = 12f;
    [Tooltip("Savrulduktan sonra hiç fren uygulanmayan süre (s). Büyüdükçe savrulma daha uzun sürer.")]
    public float knockbackGrace = 0.6f;

    [Header("Dönüş")]
    [Tooltip("Top dururken kalan dönüşün sönme hızı (rad/s²). Büyüdükçe daha çabuk durur.")]
    public float spinBraking = 30f;
    [Tooltip("Top bu hızın altındaysa duruyor sayılır (m/s).")]
    public float restSpeed = 0.1f;

    [Header("Zıplama")]
    [Tooltip("Zıplama yüksekliği (m). GDD: 1")]
    public float jumpHeight = 1f;
    [Tooltip("Tuşa biraz erken ya da kenardan biraz geç basmayı affeden süre (s).")]
    public float jumpForgiveness = 0.1f;

    [Header("Boost (Shift basılı)")]
    [Tooltip("Boost sırasındaki en yüksek hız (m/s). GDD: 8")]
    public float boostSpeed = 8f;
    [Tooltip("Boost sırasındaki hızlanma (m/s²).")]
    public float boostAcceleration = 30f;
    [Tooltip("Dolu stamina ile kaç saniye boost yapılır. GDD: 3")]
    public float staminaSeconds = 3f;
    [Tooltip("Shift bırakıldıktan kaç saniye sonra stamina dolmaya başlar. (GDD'de yok, varsayım)")]
    public float staminaRegenDelay = 1f;
    [Tooltip("Boş staminanın tamamen dolma süresi (s). (GDD'de yok, varsayım)")]
    public float staminaRefillSeconds = 3f;

    [Header("Dash (Ctrl / sağ tık)")]
    [Tooltip("Dash mesafesi (m). GDD: 2")]
    public float dashDistance = 2f;
    [Tooltip("Dash'in sürdüğü süre (s). Kısaldıkça daha ani olur.")]
    public float dashDuration = 0.15f;
    [Tooltip("İki dash arasındaki bekleme (s). GDD: 2")]
    public float dashCooldown = 2f;
    [Header("Pirinç atışı (sol tık)")]
    [Tooltip("İki atış arasındaki bekleme (s). GDD: 3")]
    public float throwCooldown = 3f;
    [Tooltip("Pirincin hızı (m/s).")]
    public float throwSpeed = 15f;
    [Tooltip("Pirinç kaç saniye sonra kaybolur (menzil = hız x süre).")]
    public float throwLifetime = 1.5f;
    [Tooltip("Model yokken kullanılan kürenin çapı (m).")]
    public float riceSize = 0.3f;
    [Tooltip("Vurulan hedefin hız çarpanı. GDD: 0.5")]
    [Range(0f, 1f)] public float slowMultiplier = 0.5f;
    [Tooltip("Yavaşlatma süresi (s). GDD: 2")]
    public float slowSeconds = 2f;
}
