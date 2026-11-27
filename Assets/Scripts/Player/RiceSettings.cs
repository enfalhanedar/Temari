using UnityEngine;

/// <summary>
/// Pirinç atışının bütün ayarları (sol tık). Tık = hızlı atış (hafif hedef yardımıyla),
/// basılı tut = nişan (yörünge ve düşüş noktası görünür), bırak = at.
/// Topak gerçek bir yay çizer; Temari'nin hızı atışın hızına ve menziline eklenir.
/// Temari > Setup Rice Throw bu asset'i, görsel materyalleri oluşturur ve sahnedeki Temari'ye bağlar.
/// </summary>
[CreateAssetMenu(fileName = "RiceSettings", menuName = "Temari/Rice Settings")]
public class RiceSettings : ScriptableObject
{
    [Header("Atış hakkı")]
    [Tooltip("Aynı anda taşınabilen topak sayısı.")]
    [Min(1)] public int charges = 2;
    [Tooltip("Bir topağın yeniden dolma süresi (s). Topaklar sırayla dolar.")]
    [Min(0.1f)] public float rechargeSeconds = 3f;

    [Header("Tık ve nişan")]
    [Tooltip("Tuş bundan uzun basılı tutulursa nişan moduna geçilir (s). Daha kısa basış hızlı atıştır.")]
    [Min(0.05f)] public float holdThreshold = 0.18f;
    [Tooltip("Nişan alırken Temari'nin en yüksek hız çarpanı (0.7 = %70).")]
    [Range(0.1f, 1f)] public float aimMoveSpeedMultiplier = 0.7f;
    [Tooltip("Nişan noktası bir hedefe bu kadar yakınsa (m) nişan o hedefe kilitlenir.")]
    [Min(0f)] public float aimSnapRadius = 1.5f;

    [Header("Uçuş")]
    [Tooltip("Topağın temel yatay hızı (m/s). Uçuş süresi = mesafe / yatay hız.")]
    [Min(1f)] public float horizontalSpeed = 13f;
    [Tooltip("Temari'nin atış yönündeki hızının ne kadarı atışa eklenir. İleri giderken atış hızlanır ve uzar, geri giderken kısalır.")]
    [Range(0f, 1f)] public float momentumInherit = 0.6f;
    [Tooltip("Geriye atarken yatay hızın düşebileceği en alt değer (m/s).")]
    [Min(0.5f)] public float minHorizontalSpeed = 6f;
    [Tooltip("Yerçekimi çarpanı. 1'den küçükse topak süzülür, daha yumuşak bir yay çizer.")]
    [Range(0.1f, 2f)] public float gravityScale = 0.6f;
    [Tooltip("En kısa uçuş süresi (s). Yakına atışlarda da küçük bir yay olsun.")]
    [Min(0.05f)] public float minFlightTime = 0.35f;
    [Tooltip("Temel hızla en uzak hedef mesafesi (m). Momentumla oranlı olarak artar ya da azalır.")]
    [Min(1f)] public float maxRange = 18f;
    [Tooltip("Hedef yokken hızlı atışın düştüğü mesafe (m).")]
    [Min(1f)] public float tapRange = 10f;
    [Tooltip("Topak hiçbir şeye değmezse bu süreden sonra kaybolur (s).")]
    [Min(0.5f)] public float maxLifetime = 4f;
    [Tooltip("Topağın çarpışma yarıçapı (m). Görsel boyut da buna göre ayarlanır.")]
    [Min(0.02f)] public float radius = 0.15f;
    [Tooltip("Topağın çıktığı nokta: Temari'nin merkezinin bu kadar üstü (m).")]
    public float spawnHeight = 0.6f;
    [Tooltip("Topağın çarpabileceği katmanlar.")]
    public LayerMask collisionMask = ~0;
    [Tooltip("Uçuş ve önizlemenin hesap adımı (s). İkisi aynı adımı kullanır, böylece çizilen yol birebir doğru olur.")]
    [Range(0.005f, 0.05f)] public float simulationStep = 0.02f;

    [Header("Hedef yardımı (hızlı atış)")]
    [Tooltip("Kameranın baktığı yönün bu açısı (derece) içindeki hedefler seçilebilir.")]
    [Range(0f, 45f)] public float assistAngle = 15f;
    [Tooltip("Hedef yardımının çalıştığı en uzak mesafe (m).")]
    [Min(1f)] public float assistRange = 16f;

    [Header("Etki")]
    [Tooltip("Vurulan hedefin hız çarpanı. GDD: 0.5")]
    [Range(0f, 1f)] public float slowMultiplier = 0.5f;
    [Tooltip("Yavaşlatma süresi (s). GDD: 2")]
    [Min(0f)] public float slowSeconds = 2f;

    [Header("Görsel")]
    [Tooltip("Model yokken uçan kürenin materyali.")]
    public Material riceMaterial;
    [Tooltip("Yörünge çizgisinin materyali (noktalı doku).")]
    public Material aimLineMaterial;
    [Tooltip("Düşüş noktasındaki ensō halkasının materyali.")]
    public Material aimRingMaterial;
    public Color aimColor = new Color(0.98f, 0.95f, 0.86f, 0.9f);
    [Tooltip("Nişan bir hedefe kilitlendiğinde ya da yol bir hedefe çarpacaksa kullanılan renk.")]
    public Color aimTargetColor = new Color(0.86f, 0.27f, 0.18f, 0.95f);
    [Min(0.01f)] public float aimLineWidth = 0.12f;
    [Tooltip("Noktalı çizgide iki nokta arası (m).")]
    [Min(0.05f)] public float aimDotSpacing = 0.45f;
    [Tooltip("Ensō halkasının çapı (m).")]
    [Min(0.1f)] public float aimRingSize = 1.3f;
}
