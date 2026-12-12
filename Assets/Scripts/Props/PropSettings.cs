using UnityEngine;

/// <summary>
/// Etkileşimli sahne objelerinin ayarları: zıplatan mochi ve itilebilir kutu.
/// Oluşturmak için: Temari > Kitchen > Build Level (ilk çalıştırmada Assets/Settings/PropSettings.asset üretilir)
/// ya da Project'te sağ tık > Create > Temari > Prop Settings.
/// </summary>
[CreateAssetMenu(fileName = "PropSettings", menuName = "Temari/Prop Settings")]
public class PropSettings : ScriptableObject
{
    [Header("Mochi: zıplatma")]
    [Tooltip("Mochi'ye üstten değince topun çıkacağı yükseklik (m). Zıplama 1 m; raflar arası 1-1.5 m.")]
    [Min(0.5f)] public float mochiBounceHeight = 3f;
    [Tooltip("Space basılı tutulursa çıkılan yükseklik (m).")]
    [Min(0.5f)] public float mochiHeldBounceHeight = 4f;
    [Tooltip("Sekerken yatay hızın korunan oranı. 1 = hiç kaybolmaz.")]
    [Range(0f, 1f)] public float mochiKeepHorizontal = 0.85f;
    [Tooltip("İki sekme arasındaki en kısa süre (s).")]
    [Min(0.05f)] public float mochiCooldown = 0.25f;

    [Header("Mochi: ezilme (görsel)")]
    [Tooltip("Temasta yüksekliğin ezilme oranı (0.35 = %35 basık).")]
    [Range(0f, 0.8f)] public float mochiSquash = 0.35f;
    [Tooltip("Ezilirken genişleme (yüksekliğin kaybının bu oranı kadar yana yayılır).")]
    [Range(0f, 1.5f)] public float mochiWiden = 0.5f;
    [Tooltip("Toparlanma yayının sertliği. Yüksek = hızlı.")]
    [Min(1f)] public float mochiStiffness = 140f;
    [Tooltip("Toparlanma sönümü. Düşük = daha çok jöle gibi titrer.")]
    [Min(0f)] public float mochiDamping = 9f;

    [Header("Mochi: un bulutu")]
    [Tooltip("Sekmede çıkan un bulutu parçacığı sayısı (sert inişte bu kadar, hafifte yarısı).")]
    [Min(0)] public int mochiPuffCount = 18;
    [Tooltip("Un bulutu parçacık boyu aralığı (m).")]
    public Vector2 mochiPuffSize = new Vector2(0.35f, 0.8f);
    [Tooltip("Un bulutunun yana yayılma hızı (m/s).")]
    [Min(0f)] public float mochiPuffSpeed = 2.2f;
    [Tooltip("Un bulutunun ömrü (s).")]
    [Min(0.05f)] public float mochiPuffLifetime = 0.8f;

    [Header("Senbei: kırılma")]
    [Tooltip("Üstüne basıldıktan sonra çatlayıp sallandığı süre (s); sonra kırılır.")]
    [Min(0.05f)] public float senbeiCrackTime = 0.55f;
    [Tooltip("Çatlarken sallanma genliği (m).")]
    [Min(0f)] public float senbeiShake = 0.05f;
    [Tooltip("Çatlarken eğilme açısı (derece).")]
    [Min(0f)] public float senbeiTilt = 4f;
    [Tooltip("Kırılınca parçaların dağılma hızı (m/s).")]
    [Min(0f)] public float senbeiPieceSpeed = 2f;
    [Tooltip("Parçaların görünür kaldığı süre (s); sonunda küçülüp kaybolur.")]
    [Min(0.1f)] public float senbeiPieceLifetime = 1.4f;
    [Tooltip("Kırıldıktan sonra yeniden oluşma süresi (s).")]
    [Min(0.5f)] public float senbeiRespawnTime = 4f;
    [Tooltip("Kırılırken çıkan kırıntı sayısı.")]
    [Min(0)] public int senbeiCrumbCount = 30;

    [Header("Buhar (seiro): kaldırma")]
    [Tooltip("Buharın en güçlü kaldırma ivmesi (m/s²). Yerçekimi 9.81: bunun üstü topu yükseltir. Her sepetin SteamVent'inde çarpanı var.")]
    [Min(0f)] public float steamLiftAcceleration = 15f;
    [Tooltip("Buharın topu çıkarabildiği en yüksek dikey hız (m/s). Düşük = yumuşak, süzülerek yükselme.")]
    [Min(0.1f)] public float steamMaxRiseSpeed = 4f;
    [Tooltip("Buhar sütununun yarıçapı (m). SteamVent'teki genişlik çarpanıyla çarpılır.")]
    [Min(0.2f)] public float steamRadius = 2f;
    [Tooltip("Dikey hızın hedefe yaklaşma hızı (1/s). Yüksek = sert, düşük = yumuşak; aynı zamanda salınımı söndürür.")]
    [Min(0.1f)] public float steamResponse = 2.5f;
    [Tooltip("Buhara girince kuvvetin tam güce çıkma süresi (s): ani fırlatma olmaz.")]
    [Min(0f)] public float steamRampTime = 0.45f;
    [Tooltip("Sütunun üstündeki zayıflama bölgesi (yüksekliğin oranı). Top bu bölgenin içinde süzülerek dengede kalır.")]
    [Range(0.05f, 0.9f)] public float steamTopFade = 0.35f;
    [Tooltip("Kenara doğru zayıflamanın başladığı yer (yarıçapın oranı). Altında tam güç.")]
    [Range(0f, 0.95f)] public float steamCoreFraction = 0.72f;

    [Header("Buhar (seiro): havada kontrol")]
    [Tooltip("Buharın içinde yatay hızı yavaşça söndürür (1/s): top savrulmaz, yönlendirmesi kolay olur.")]
    [Min(0f)] public float steamHorizontalDrag = 1.4f;
    [Tooltip("Yön tuşuna basılmıyorsa topu sütunun ortasına çeken hafif ivme (m/s²).")]
    [Min(0f)] public float steamCentering = 1.2f;
    [Tooltip("Akışlı buharın (son sepet) topu akış yönüne hızlandırma ivmesi (m/s²). Akış hızı SteamVent'te.")]
    [Min(0f)] public float steamDriftAcceleration = 5f;

    [Header("Buhar (seiro): görsel")]
    [Tooltip("Saniyede çıkan buhar parçacığı (sütun başına; genişlikle artar).")]
    [Min(0f)] public float steamParticleRate = 16f;
    [Tooltip("Buhar parçacığı boyu aralığı (m).")]
    public Vector2 steamParticleSize = new Vector2(1.4f, 2.8f);
    [Tooltip("Buharın rengi ve opaklığı.")]
    public Color steamParticleColor = new Color(1f, 0.98f, 0.94f, 0.32f);

    [Header("İtilebilir kutu")]
    [Tooltip("Kütle (kg). Top 1 kg: ağır kutu topun çarpmasıyla zıplamaz, yalnızca itme hızıyla kayar.")]
    [Min(0.1f)] public float boxMass = 20f;
    [Tooltip("İtilirken kutunun en yüksek hızı (m/s). Topun yarısı kadar: kontrollü itme.")]
    [Min(0.1f)] public float boxPushSpeed = 2.5f;
    [Tooltip("İtilirken hızlanma (m/s²).")]
    [Min(0.1f)] public float boxPushAcceleration = 10f;
    [Tooltip("İtilmediğinde durma hızı (m/s²): kutu kaymaya devam etmez.")]
    [Min(0f)] public float boxIdleBraking = 8f;
    [Tooltip("Kutunun zeminle sürtünmesi.")]
    [Range(0f, 1f)] public float boxFriction = 0.05f;
    [Tooltip("Kutu başlangıç yüksekliğinin bu kadar altına düşerse başlangıç yerine döner (m).")]
    [Min(0.5f)] public float boxResetDepth = 3f;
    [Tooltip("Düşen kutunun yerine dönmeden önce beklediği süre (s).")]
    [Min(0f)] public float boxResetDelay = 1f;
}
