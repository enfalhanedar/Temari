using UnityEngine;

/// <summary>
/// 3D sakura yapraklarının ayarları: ana menüde kameranın önünde süzülen yapraklar ve oyunda ağaçlardan düşenler.
/// Yapraklar Unity parçacık sistemiyle çizilir (mesh parçacık). Rüzgâr bir WindZone'dan gelir;
/// WindGusts esintiyi zamanla değiştirir. Temari > Setup Leaves bu değerleri sahnedeki parçacık sistemlerine uygular
/// (değer değiştirildikten sonra araç tekrar çalıştırılır).
/// </summary>
[CreateAssetMenu(fileName = "LeafSettings", menuName = "Temari/Leaf Settings")]
public class LeafSettings : ScriptableObject
{
    [Header("Görünüm")]
    [Tooltip("Yaprak mesh'leri (kıvrık sakura yaprakları). Araç üretir.")]
    public Mesh[] meshes;
    [Tooltip("Yaprak materyali (ışık alan parçacık materyali). Araç üretir.")]
    public Material material;
    [Tooltip("Yaprak renkleri: her yaprak bu geçişten rastgele bir renk alır.")]
    public Gradient colors = DefaultColors();
    [Tooltip("Kendi eksenlerinde dönme hızı (radyan/s).")]
    [Min(0f)] public float spin = 2.2f;
    [Tooltip("Havada salınma (gürültü) gücü ve sıklığı.")]
    [Min(0f)] public float flutterStrength = 0.45f;
    [Min(0.01f)] public float flutterFrequency = 0.45f;

    [Header("Oyun içi (ağaçlardan düşen)")]
    [Tooltip("Ağaç başına saniyede düşen yaprak.")]
    [Min(0f)] public float leavesPerTreePerSecond = 2.6f;
    [Tooltip("Ağaç başına aynı anda en fazla yaprak.")]
    [Range(1, 100)] public int maxPerTree = 40;
    [Tooltip("Yaprak boyu aralığı (m).")]
    public Vector2 treeLeafSize = new Vector2(0.12f, 0.2f);
    [Header("Oyun içi: yaprak kartlı (mutfak) ağaçlar")]
    [Tooltip("Yukarıdaki yoğunluğun geçerli olduğu taç alanı (m²). Daha geniş taçlarda yaprak sayısı alanla artar. Momentum ağaçlarını etkilemez.")]
    [Min(1f)] public float cardTreeReferenceArea = 36f;
    [Tooltip("Alanla artışın en fazla çarpanı.")]
    [Min(1f)] public float cardTreeMaxDensity = 12f;
    [Tooltip("Kartlı ağaç başına aynı anda en fazla yaprak.")]
    [Min(1)] public int cardTreeMaxLeaves = 400;
    [Tooltip("Kartlı ağaçlarda yaprak boyu çarpanı (oyun kamerasından okunabilsin).")]
    [Min(0.1f)] public float cardTreeLeafScale = 1.5f;

    [Tooltip("Düşme hızı aralığı (m/s). Yaprak, tacın yüksekliğine göre tam yere inerken küçülüp kaybolur.")]
    public Vector2 fallSpeed = new Vector2(0.45f, 0.75f);
    [Tooltip("Rüzgârın yaprakları sürükleme gücü (WindZone etkisinin çarpanı).")]
    [Min(0f)] public float windInfluence = 0.35f;

    [Header("Ana menü")]
    [Tooltip("Saniyede yaprak.")]
    [Min(0f)] public float menuRate = 14f;
    [Tooltip("Yaprak boyu aralığı (m); kameraya yakın oldukları için büyük.")]
    public Vector2 menuLeafSize = new Vector2(0.2f, 0.34f);
    [Tooltip("Ömür aralığı (s).")]
    public Vector2 menuLifetime = new Vector2(7f, 10f);

    [Header("Rüzgâr")]
    [Tooltip("Rüzgârın estiği yön (dünya, yatay).")]
    public Vector3 windDirection = new Vector3(1f, 0f, 0.35f);
    [Tooltip("Sakin anlardaki rüzgâr gücü.")]
    [Min(0f)] public float windBase = 0.35f;
    [Tooltip("Esinti anında eklenen güç.")]
    [Min(0f)] public float gustStrength = 0.9f;
    [Tooltip("Esintilerin ortalama aralığı (s).")]
    [Min(0.5f)] public float gustPeriod = 7f;
    [Tooltip("Rüzgâr yönünün salınma açısı (derece).")]
    [Range(0f, 90f)] public float directionWander = 20f;

    static Gradient DefaultColors()
    {
        var g = new Gradient();
        g.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.93f, 0.95f), 0f),
                new GradientColorKey(new Color(0.98f, 0.76f, 0.83f), 0.55f),
                new GradientColorKey(new Color(0.93f, 0.6f, 0.72f), 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }
}
