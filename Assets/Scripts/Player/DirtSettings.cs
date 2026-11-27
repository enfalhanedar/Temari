using UnityEngine;

/// <summary>
/// Temari'nin kirlenmesi (yalnızca görsel; hız, puan ve tarifi etkilemez). Kirleten zeminde (SurfaceSettings'te
/// "dirties" işaretli, ör. toprak) yuvarlandıkça topun yere değdiği noktaya küçük 3D toprak kırıntıları yapışır;
/// top döndükçe yüzeye dağılırlar. Diğer zeminlerde yuvarlandıkça yere değen kırıntılar kopar ve küçük parçalara
/// ufalanıp düşer. Pirincin kendi materyali hiç değişmez. Temari > Setup Dirt oluşturur ve bağlar.
/// </summary>
[CreateAssetMenu(fileName = "DirtSettings", menuName = "Temari/Dirt Settings")]
public class DirtSettings : ScriptableObject
{
    [Header("Birikme ve dökülme")]
    [Tooltip("Toprakta yuvarlanılan her metrede yapışan kırıntı sayısı.")]
    [Min(0f)] public float pickupPerMeter = 3f;
    [Tooltip("Temiz zeminde, yavaş yuvarlanırken her metrede kopan kırıntı sayısı.")]
    [Min(0f)] public float shedPerMeter = 4f;
    [Tooltip("Hızlı yuvarlanırken dökülme bu katına çıkar (fastSpeed'de tam etki).")]
    [Min(1f)] public float fastShedMultiplier = 2.5f;
    [Tooltip("Dökülmenin en hızlı olduğu yuvarlanma hızı (m/s).")]
    [Min(0.1f)] public float fastSpeed = 8f;

    [Header("İniş darbesi")]
    [Tooltip("Bu düşüş hızının (m/s) altındaki inişler kırıntı döktürmez.")]
    [Min(0f)] public float landMinSpeed = 1.5f;
    [Tooltip("Bu düşüş hızında (m/s) bütün kırıntılar dökülür. Normal zıplamanın inişi ~4.4 m/s'dir.")]
    [Min(0.1f)] public float landFullSpeed = 6f;
    [Tooltip("Darbe eğrisi: 1'den küçükse orta şiddetteki inişler de kirin büyük kısmını döker " +
             "(0.5 ile normal bir zıplama ~%80'ini, ikincisi kalanını döker).")]
    [Range(0.2f, 2f)] public float landCurve = 0.5f;
    [Tooltip("Darbeyle fırlayan parçaların topun yüzeyinden dışa savrulma hızı (m/s).")]
    [Min(0f)] public float landKick = 2.2f;
    [Tooltip("Topun üzerinde en fazla kırıntı sayısı (performans ve pirincin görünür kalması için).")]
    [Range(1, 150)] public int maxCrumbs = 80;
    [Tooltip("Kırıntının yapıştığı yerin, topun yere değdiği noktadan en fazla sapması (derece). Büyüdükçe düz giderken " +
             "de kırıntılar tek bir çizgi yerine geniş bir bant hâlinde yayılır.")]
    [Range(0f, 80f)] public float spreadAngle = 50f;

    [Header("Kırıntılar")]
    [Tooltip("Kırıntı boyutu aralığı (m).")]
    public Vector2 sizeRange = new Vector2(0.04f, 0.08f);
    [Tooltip("Kırıntının pirince gömülme oranı (boyutunun katı): yapışmış görünsün.")]
    [Range(0f, 0.8f)] public float embed = 0.45f;
    [Tooltip("Kırıntıların materyalleri (toprak tonları); her kırıntıya biri rastgele verilir.")]
    public Material[] materials;
    [Tooltip("Malzeme parçalarının (karides, nori...) üstüne kırıntı konmaz; aradaki pay (m).")]
    [Min(0f)] public float toppingClearance = 0.03f;
    [Tooltip("Yapışırken büyüyerek belirme süresi (s).")]
    [Min(0.01f)] public float popInSeconds = 0.12f;

    [Header("Ufalanma")]
    [Tooltip("Kopan bir kırıntının bölündüğü parça sayısı (en az, en çok).")]
    public Vector2Int fragmentsPerCrumb = new Vector2Int(2, 3);
    [Tooltip("Parçaların kırıntıya göre boyutu.")]
    [Range(0.1f, 1f)] public float fragmentScale = 0.5f;
    [Tooltip("Parçaların savrulma hızı (m/s); topun hızının bir kısmı da eklenir.")]
    [Min(0f)] public float fragmentKick = 1.3f;
    [Tooltip("Yere düşen parçanın kalma süresi (s); sonra küçülüp kaybolur.")]
    [Min(0.1f)] public float fragmentRestSeconds = 0.8f;
    [Tooltip("Aynı anda en fazla düşen parça.")]
    [Range(1, 250)] public int maxFragments = 120;
}
