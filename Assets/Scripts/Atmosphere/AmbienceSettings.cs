using UnityEngine;

/// <summary>
/// Çevresel canlılık ayarları: shader rüzgârı (bitkiler, perdeler, sıvı), kedinin nefesi, buhar ve sıvı teması.
/// Temel efektler bunlardır; nihai VFX cilası (M3) aynı asset'in değerleriyle yapılır.
/// Oluşturmak için: Temari > Kitchen > Build Level (ilk çalıştırmada Assets/Settings/AmbienceSettings.asset üretilir).
/// </summary>
[CreateAssetMenu(fileName = "AmbienceSettings", menuName = "Temari/Ambience Settings")]
public class AmbienceSettings : ScriptableObject
{
    [Header("Shader rüzgârı")]
    [Tooltip("WindZone gücünün shader'lara geçen çarpanı (bitki salınımı, perde, sıvı dalgacıkları).")]
    [Min(0f)] public float shaderWindScale = 1f;
    [Tooltip("Esinti hissi: WindZone türbülansının shader'daki etkisi.")]
    [Range(0f, 1f)] public float gustInfluence = 0.7f;

    [Header("Kedi nefesi")]
    [Tooltip("Bir nefesin süresi (s). Uyuyan kedi: 3-4 s.")]
    [Min(0.5f)] public float breathPeriod = 3.4f;
    [Tooltip("Nefeste gövdenin şişme oranı (0.03 = %3).")]
    [Range(0f, 0.1f)] public float breathAmount = 0.03f;

    [Header("Buhar")]
    [Min(0f)] public float steamRate = 3.5f;
    public Vector2 steamLifetime = new Vector2(2.2f, 3.4f);
    [Tooltip("Buhar bulutlarının boyu (m), ömür boyunca büyür.")]
    public Vector2 steamSize = new Vector2(0.9f, 1.6f);
    [Min(0f)] public float steamRiseSpeed = 0.9f;
    public Color steamColor = new Color(1f, 0.97f, 0.92f, 0.22f);

    [Header("Sıvı teması")]
    [Tooltip("Temari sıvıya bu yükseklik farkı (m) içindeyse halkalar oluşur.")]
    [Min(0f)] public float contactHeight = 0.7f;
    [Tooltip("Halkaların sönme hızı (1/s).")]
    [Min(0.1f)] public float contactFade = 2.5f;

    [Header("Gölge menzili (yalnızca bu sahne)")]
    [Tooltip("Güneş gölgesinin çizildiği en uzak mesafe (m). Proje ayarı (Quality) diğer sahneler için değişmez.")]
    [Min(1f)] public float shadowDistance = 60f;
    [Tooltip("Gölge kademesi: 1, 2 veya 4. Az kademe GPU'yu rahatlatır; mutfak kompakt olduğu için 2 yeterli.")]
    [Range(1, 4)] public int shadowCascades = 2;
    [Tooltip("Sahne gölge menzili yalnız bu Quality seviyesinden (index; Project Settings > Quality sırası) itibaren uygulanır. " +
             "Altındaki kademeler kendi gölge ayarlarını kullanır. 0 = her kademede uygulanır (eski davranış).")]
    [Min(0)] public int minQualityLevel = 0;
}
