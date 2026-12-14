using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SE417 açık arenasının greybox yerleşimi. Temari > SE417 > Generate Arena Greybox bu değerlerden üretir.
/// Arena dünya merkezindedir (0, 0, 0); düz zemin y 0'dır. Tüm ölçüler metredir.
/// - Zemin (Unity Terrain):
///   - Alan bükülmesiyle (domain warp) organik görünen yuvarlak tepeler, çukurlar ve gürültü.
///   - Merkezde lob'lu organik tepe ve tabak düzlüğü.
///   - Kıvrımlı, eğimli momentum kanalları (yarım boru).
///   - Tepeye çıkan rotalar (spline yollar).
///   - Terrain'e gömülü kicker'lar.
///   - Genişliği değişen sakura nehri yatağı.
///   - Asimetrik doğal sınır: yüksekliği, genişliği ve uzaklığı yöne göre değişir.
/// - Mesh'ler: köprüler, nehir yüzeyi, akan yapraklar ve görünmez güvenlik duvarı.
/// - Süsleme (props): Level01 modelleri (torii, sakura, bambu, fener, basamak taşı, mochi) ve greybox yapılar.
/// lockTerrain açıkken terrain yükseklikleri yeniden yazılmaz (elle şekillendirme korunur); mesh'ler yine üretilir.
/// Değerler geçicidir; level tasarımıyla ayarlanır.
/// </summary>
[CreateAssetMenu(fileName = "ArenaLayout", menuName = "Temari/SE417/Arena Layout")]
public class ArenaLayoutSettings : ScriptableObject
{
    /// <summary>Yumuşak tepe (negatif yükseklik = çukur). stretch > 1 tepeyi angle yönünde uzatır.</summary>
    [Serializable]
    public class Hill
    {
        public Vector2 position;
        public float height = 4f;
        public float radius = 8f;
        public float stretch = 1f;
        [Tooltip("Uzama yönü (derece, +z = 0, saat yönünde).")]
        public float angle;
    }

    /// <summary>
    /// Rota: zemini noktaların yüksekliğine (y) getiren yol. Omuzlar arazinin kendisine yumuşakça bağlanır.
    /// Virajlarda dış kenar bank kadar yükselir. Başlangıçtaki fadeIn bölümünde yol araziden çıkar.
    /// </summary>
    [Serializable]
    public class Route
    {
        public string name;
        public List<Vector3> points = new List<Vector3>();
        public float halfWidth = 2.5f;
        public float shoulder = 7f;
        public float bank = 0.6f;
        [Range(0f, 0.5f)] public float fadeIn = 0.15f;
        [Tooltip("Açıkken yol araziyi yalnız yükseltir (sırt); kapalıyken yamaca da oyulur (bank).")]
        public bool raiseOnly;
    }

    /// <summary>Momentum kanalı: araziye oyulan kıvrımlı yarım boru. Virajlarda dış duvar bank kadar yükselir.</summary>
    [Serializable]
    public class Channel
    {
        public string name;
        public List<Vector2> points = new List<Vector2>();
        public float halfWidth = 6f;
        public float depth = 2f;
        public float bank = 1.2f;
    }

    [Serializable]
    public class Bridge
    {
        [Tooltip("Köprünün nehir üzerindeki yaklaşık yeri (x, z). En yakın nehir noktasına oturur.")]
        public Vector2 near;
        public float width = 3f;
        [Tooltip("Kemerin ortadaki yüksekliği (uçların üstünde).")]
        public float arch = 1.2f;
        public bool rails = true;
    }

    /// <summary>Terrain'e gömülü kicker: rampa, dudak ve yumuşak iniş. Mesh değildir.</summary>
    [Serializable]
    public class Kicker
    {
        [Tooltip("Rampanın başladığı nokta (x, z).")]
        public Vector2 position;
        [Tooltip("Topun fırlayacağı yön (derece, +z = 0, saat yönünde).")]
        public float yaw;
        public float length = 6f;
        public float height = 1.6f;
        public float width = 4f;
        [Tooltip("Dudaktan sonra zemine iniş mesafesi.")]
        public float runout = 3f;
        [Tooltip("Yanlardaki yumuşak geçiş.")]
        public float shoulder = 2.5f;
    }

    public enum PropKind
    {
        Torii, SakuraWeeping, SakuraFar, BambooGrove, StoneLantern, SteppingStone, Rock, Pavilion, Deck,
        MochiPost, Chopsticks, SummitShrine,
    }

    /// <summary>
    /// Süsleme ve oynanış objesi. Konumun y'si zeminden yüksekliktir (MochiPost'ta direk tepesinin mutlak y'si).
    /// Yeniden kullanılan modeller Level01 FBX'lerinden, greybox yapılar araçtan gelir.
    /// </summary>
    [Serializable]
    public class Prop
    {
        public PropKind kind;
        public Vector3 position;
        [Tooltip("Derece, +z = 0, saat yönünde. Torii'de geçiş yönü.")]
        public float yaw;
        [Tooltip("Greybox ölçüsü (deck/pavilion: genişlik, yükseklik, derinlik; rock: boyut). Modellerde x = ölçek.")]
        public Vector3 size = Vector3.one;
        public int variant;
    }

    [Tooltip("Üretim aracı eski sürümlü asset'i yeni varsayılanlarla yeniler.")]
    public int layoutVersion;

    [Header("Terrain")]
    public bool lockTerrain;
    public float terrainSize = 140f;
    public float terrainHeight = 40f;
    [Tooltip("Terrain tabanının düz zeminin ne kadar altında olduğu.")]
    public float groundOffset = 8f;
    public int heightmapResolution = 513;
    public float noiseAmplitude = 1.4f;
    public float noiseScale = 0.03f;
    [Tooltip("Tepelerin ve gürültünün organik görünmesi için koordinat bükülmesi (m).")]
    public float warpAmount = 4f;
    public float warpScale = 0.03f;
    public int seed = 17;

    [Header("Doğal sınır (asimetrik)")]
    public float boundaryRadius = 44f;
    [Tooltip("Sınır uzaklığının yöne göre değişimi (±m).")]
    public float boundaryRadiusVariation = 6f;
    [Tooltip("Sınırın basıklığı (0 = daire).")]
    [Range(0f, 0.3f)] public float boundaryEllipse = 0.1f;
    public float boundaryEllipseAngle = 35f;
    public float boundaryMinHeight = 3f;
    public float boundaryMaxHeight = 12f;
    public float boundaryMinWidth = 9f;
    public float boundaryMaxWidth = 18f;
    [Tooltip("Görünmez güvenlik duvarının yarıçapı (sınır yamacının arkasında).")]
    public float safetyWallRadius = 64f;

    [Header("Merkez tepe ve tabak düzlüğü")]
    public float plateauHeight = 9f;
    public float plateauRadius = 4.5f;
    public float plateauSkirt = 4f;

    [Header("Tepeler (merkez tepe lob'ları, yuvarlak tepeler, çukurlar ve sınır tepeleri)")]
    public List<Hill> hills = new List<Hill>();

    [Header("Rotalar ve momentum kanalları")]
    public List<Route> routes = new List<Route>();
    public List<Channel> channels = new List<Channel>();

    [Header("Sakura nehri")]
    public List<Vector2> riverPoints = new List<Vector2>();
    public float riverBedHalfWidth = 2.6f;
    public float riverBankHalfWidth = 7.5f;
    [Tooltip("Genişliğin nehir boyunca değişimi (0 = sabit).")]
    [Range(0f, 0.7f)] public float riverWidthVariation = 0.45f;
    public float riverBedY = -1.4f;
    public float riverPondRadius = 6.5f;
    public float riverEndPondRadius = 5f;
    [Tooltip("Greybox nehir yüzeyinin yüksekliği.")]
    public float riverWaterY = -0.55f;

    [Tooltip("Suyun üstünde akan yaprakların saniyedeki sayısı (nehir parçası başına).")]
    public float riverPetalRate = 1.2f;
    public float riverPetalSpeed = 0.7f;
    public Vector2 riverPetalSize = new Vector2(0.12f, 0.22f);

    [Header("Köprüler ve kicker'lar")]
    public List<Bridge> bridges = new List<Bridge>();
    public List<Kicker> kickers = new List<Kicker>();

    [Header("Süsleme ve oynanış objeleri")]
    public List<Prop> props = new List<Prop>();
}
