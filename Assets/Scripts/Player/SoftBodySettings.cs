using UnityEngine;

/// <summary>
/// Pirinç topunun görsel yumuşaklık ayarları (TemariSoftBody).
/// Yalnızca görüntüyü etkiler; fizik, collider ve hareket değişmez.
/// Oluşturmak için: Project penceresinde sağ tık > Create > Temari > Soft Body Settings
/// </summary>
[CreateAssetMenu(fileName = "SoftBodySettings", menuName = "Temari/Soft Body Settings")]
public class SoftBodySettings : ScriptableObject
{
    [Header("Temas yassılması (yerel)")]
    [Tooltip("Yere değerken alt yüzeyin ne kadar yassılacağı (yarıçapa oranla).")]
    [Range(0f, 0.2f)] public float contactFlatten = 0.05f;
    [Tooltip("Yassılmanın kenarlara yumuşak geçiş genişliği (yarıçapa oranla). Büyüdükçe daha yuvarlak kenar.")]
    [Range(0.01f, 0.5f)] public float contactSoftness = 0.12f;
    [Tooltip("Yassılan hacmin yanlara taşma oranı (hacim kaybını önler).")]
    [Range(0f, 1f)] public float contactBulge = 0.6f;
    [Tooltip("Hız arttıkça temas yassılmasının azalma oranı (m/s başına). Hızlı yuvarlanırken daha az yassı.")]
    [Range(0f, 0.2f)] public float flattenSpeedFalloff = 0.04f;
    [Tooltip("Yerden ayrılınca yassılmanın bırakılma süresi (s). Hafif yapışkanlık hissi verir.")]
    [Range(0.01f, 0.5f)] public float releaseTime = 0.09f;

    [Header("Hıza bağlı uzama")]
    [Tooltip("Yerde, yatay hızın m/s başına uzama oranı.")]
    [Range(0f, 0.05f)] public float rollStretch = 0.008f;
    [Tooltip("Havada, dikey hızın m/s başına uzama oranı (zıplama ve düşüş).")]
    [Range(0f, 0.05f)] public float airStretch = 0.014f;
    [Tooltip("Dash sırasında hareket yönüne ek uzama.")]
    [Range(0f, 0.4f)] public float dashStretch = 0.12f;
    [Tooltip("Toplam uzamanın üst sınırı.")]
    [Range(0f, 0.5f)] public float maxStretch = 0.16f;
    [Tooltip("Uzamanın hedefe yaklaşma sertliği. Büyüdükçe daha çabuk tepki.")]
    [Min(1f)] public float stretchStiffness = 120f;
    [Tooltip("Uzama sönümü (1 = salınımsız, küçükse hafif sekme).")]
    [Range(0.3f, 1.5f)] public float stretchDamping = 0.9f;

    [Header("Çarpma ezilmesi")]
    [Tooltip("Bu hızın (m/s) altındaki temaslar ezilme yaratmaz.")]
    [Min(0f)] public float impactThreshold = 1.5f;
    [Tooltip("Eşiğin üstündeki her m/s için verilen ezilme itkisi.")]
    [Range(0f, 0.5f)] public float impactSquash = 0.07f;
    [Tooltip("Duvar çarpmalarının yer çarpmalarına göre oranı.")]
    [Range(0f, 2f)] public float wallSquashScale = 0.8f;
    [Tooltip("En fazla ezilme (eksen boyunca kısalma oranı).")]
    [Range(0f, 0.5f)] public float maxSquash = 0.22f;
    [Tooltip("Ezilmenin geri dönüş sertliği.")]
    [Min(1f)] public float squashStiffness = 260f;
    [Tooltip("Ezilme sönümü (1 = salınımsız). Pirinç hissi için 0.8–1.")]
    [Range(0.3f, 1.5f)] public float squashDamping = 0.85f;

    [Header("Normaller")]
    [Tooltip("Yassılan bölgenin normalinin temas normaline yaklaşma oranı (ışıkta yassılığı gösterir).")]
    [Range(0f, 1f)] public float flattenNormalBlend = 0.5f;
}
