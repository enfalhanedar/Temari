using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>R1 kompozisyonunun katmanı (Placement.json "layer").</summary>
public enum ToppingR1Layer { Main, Underlay, Garnish, Ribbon }

/// <summary>
/// R1 parçalarının pirinç kafesine bağlanma yolu. Onaylanan mimari (2026-12-24): SparseGpu (D2) + temas sıkıştırması.
/// Diğer yollar Aşama 3 karşılaştırmasından kalır (yalnız ölçüm ve geri dönüş için).
/// PerVertex (A): her köşe TemariSoftBody'de deforme edilir. PerPiece (B): her parça katı kalır, kafesteki üç bağ noktasına
/// göre taşınır ve döndürülür. Hybrid (C): geniş açılı parçalar ve şeritler köşe başına, küçük parçalar katı.
/// SparseCpu (D1) / SparseGpu (D2): parça başına en fazla 64 kontrol noktası kafese bağlanır; her köşe en yakın 4 kontrol
/// noktasından ağırlıklandırılır (bağ kaynak mesh başına bir kez kurulur). D1 enterpolasyonu CPU'da, D2 vertex shader'da yapar.
/// Yeni değerler yalnız sona eklenir (asset'lerde tamsayı olarak saklanır).
/// </summary>
public enum ToppingDeformMode { PerVertex, PerPiece, Hybrid, SparseCpu, SparseGpu }

[Serializable]
public class ToppingR1Entry
{
    [Tooltip("R1 malzeme adı (Placement.json 'asset'), ör. Avocado.")]
    public string key;
    [Tooltip("Bu kompozisyonu açan malzeme. Boşsa yalnız ön izleme ve testte gösterilir.")]
    public Ingredient ingredient;
    public ToppingR1Layer layer;
    [Tooltip("A, B, C varyant prefab'ları (kök pirinç merkezinde, R1 birimi: pirinç yarıçapı = 1).")]
    public GameObject[] variants = new GameObject[3];
    [Tooltip("Yalnız bilgi: Placement.json ölçüleri (A varyantı).")]
    public float polarCapDegrees, maxRadius;
    public int splitVertices;
    [Tooltip("Katman eşleri, tercih sırasıyla (R1 'layering' notlarından). Main: üstüne aynen oturduğu ana kompozisyon " +
             "(ör. Shrimp → Avocado). Underlay: altına serildiği ana kompozisyonlar. Garnish: üstüne oturduğu kompozisyonlar. " +
             "Eş yoksa kompozisyon kendi bölgesine yerleşir.")]
    public string[] restsOn = new string[0];
}

[Serializable]
public class ToppingR1Join
{
    [Tooltip("Placement.json shared_wraps kimliği, ör. EQ_nc.")]
    public string key;
    [Tooltip("Bu birleşik kökün yerini tuttuğu şerit malzemeleri (ToppingR1Entry.key).")]
    public string[] members = new string[0];
    public GameObject prefab;
}

/// <summary>
/// SE417 Challenge: Temari 15 Production R1 kompozisyonları (Aşama 3, deneysel). Varlıklar ve prefab'lar
/// Temari > SE417 > Toppings > Import R1 ile kurulur; R1 kaynak geometrisi değiştirilmez.
/// Yalnız ChallengeR1Toppings okur; ToppingLayoutSettings.r1 boşsa hiçbir şey değişmez. Değerler geçicidir.
/// </summary>
[CreateAssetMenu(fileName = "ToppingR1Set", menuName = "Temari/SE417/Topping R1 Set")]
public class ToppingR1Set : ScriptableObject
{
    [Tooltip("Kaynak paket sürümü (Placement.json 'version').")]
    public string sourceVersion;
    public List<ToppingR1Entry> entries = new List<ToppingR1Entry>();
    public List<ToppingR1Join> joins = new List<ToppingR1Join>();

    [Header("Yerleşim")]
    [Tooltip("Gösterilen varyant: 0 = A, 1 = B, 2 = C. Toplama sırasından bağımsızdır.")]
    [Range(0, 2)] public int variantIndex;
    [Tooltip("R1 birim yarıçapının karşılığı: pirinç dinlenme köşelerinin merkeze uzaklıklarının bu yüzdeliği. " +
             "0.99: alt yüzey tane uçlarına en fazla ~%1,4 R gömülür, havada kalmaz (Aşama 3 ölçümü).")]
    [Range(0f, 1f)] public float riceRadiusPercentile = 0.99f;
    [Tooltip("Ölçülen pirinç yarıçapına çarpan (kompozisyonun pirince oturuşu bununla ayarlanır).")]
    [Range(0.8f, 1.3f)] public float radiusScale = 1f;

    [Tooltip("Astra V3 şablonları (Set06–Set15). Atanırsa yerleşim ve A/B/C varyantı şablonlardan uyarlanır (ToppingR1TemplateLayout); " +
             "boşsa aşağıdaki eski kompozisyon yerleşimi ve variantIndex kullanılır.")]
    public ToppingR1Templates templates;

    [Header("Kompozisyon (Aşama 6+: beş bölge, katmanlar, uyarlanabilir ölçek)")]
    [Tooltip("Komşu kompozisyonlar, şerit ve kutup arasında bırakılan en az açı (derece).")]
    [Range(0f, 15f)] public float regionGap = 3f;
    [Tooltip("Kalabalık yarımkürede kompozisyonların açısal ölçeği bundan küçük olmaz (altında hafif örtüşme kabul edilir).")]
    [Range(0.3f, 1f)] public float minFitScale = 0.55f;
    [Tooltip("Ayak izi: kompozisyon merkezinden her yöndeki açısal uzanımın bu yüzdeliği (en uç tek köşeler sayılmaz).")]
    [Range(0.8f, 1f)] public float footprintPercentile = 0.96f;
    [Tooltip("Şerit bandının üst ve alt enlemi: şerit köşe enlemlerinin bu yüzdeliği.")]
    [Range(0.8f, 1f)] public float beltPercentile = 0.98f;
    [Tooltip("Küçültülen kompozisyonun merkezi, kenarlarının pirince gömülmesini dengelemek için bu oranda kaldırılır (0 = merkez yüzeyde).")]
    [Range(0f, 1f)] public float shrinkCenterLift = 0.5f;
    [Tooltip("Üst ve alt omuz halkalarının boylam kaydırması (derece). Alt halka ayrıca yarım aralık kaydırılır.")]
    public float upperRingPhase = 0f, lowerRingPhase = 0f;
    [Tooltip("Alt katman (shiso): eşinin ön yönüne doğru, eşin o yöndeki uzanımının bu oranı kadar kaydırılır (yaprak ucu görünsün).")]
    [Range(0f, 1f)] public float underlayOffset = 0.45f;
    [Tooltip("Alt katmanın eşine göre kendi ekseni etrafındaki dönüşü (derece).")]
    public float underlayRoll = 30f;
    [Tooltip("Garnitür eşinin ayak izinin bu oranı içinde kalır (gerekirse açısal olarak küçülür): kenardan taşan parçalar havada kalmaz.")]
    [Range(0.3f, 1f)] public float garnishFit = 0.8f;
    [Tooltip("Üste oturan katman: alt yüzey köşelerinin bu yüzdeliği desteğin üstünde kalacak kadar dışa kaldırılır.")]
    [Range(0.3f, 1f)] public float seatPercentile = 0.75f;
    [Tooltip("Oturma boşluğu (pirinç yarıçapı oranı).")]
    [Range(0f, 0.05f)] public float seatClearance = 0.005f;
    [Tooltip("Dışa kaldırma üst sınırı (pirinç merkezine göre ölçek).")]
    [Range(1f, 1.5f)] public float maxSeatLift = 1.3f;

    [Header("Deformasyon")]
    [Tooltip("Onaylı: SparseGpu (D2). Deform materyali yoksa parça katı yola düşer ve Console'a uyarı yazılır.")]
    public ToppingDeformMode deformMode = ToppingDeformMode.SparseGpu;
    [Tooltip("Hybrid: parçanın merkezinden açısal yarı genişliği bunu aşarsa köşe başına deforme edilir (derece).")]
    [Range(5f, 90f)] public float hybridPerVertexDegrees = 60f;
    [Tooltip("Hybrid: şerit katmanı her zaman köşe başına.")]
    public bool hybridRibbonsPerVertex = true;

    [Header("Seyrek kontrol noktaları (D1, D2)")]
    [Tooltip("Parça başına kontrol noktası (en fazla 64; shader dizisi). Az köşeli parçalarda köşe sayısıyla sınırlıdır.")]
    [Range(4, 64)] public int controlPoints = 32;
    [Tooltip("D1: kontrol noktaları bundan az kıpırdadıysa (m, dünya) mesh yeniden yüklenmez.")]
    [Min(0f)] public float cpuUpdateThreshold = 0.0002f;
    [Tooltip("D2: R1 materyallerinin Temari/ToppingDeform kopyaları (Import R1 Package kurar; build'e shader varyantlarını taşır).")]
    public Material[] deformSourceMaterials = new Material[0];
    public Material[] deformMaterials = new Material[0];

    [Header("Temas sıkıştırması (D1, D2; yalnız görsel)")]
    [Tooltip("Zemine ya da duvara yaklaşan kontrol noktaları temas düzleminin üstünde yumuşakça sıkıştırılır. Fizik ve collider değişmez.")]
    public bool contactCompression = true;
    [Tooltip("Sıkıştırma bandı (görsel yarıçap oranı): düzleme bundan yakın noktalar banda üstel olarak sıkıştırılır.")]
    [Range(0.005f, 0.2f)] public float contactBand = 0.04f;
    [Tooltip("Sıkışan topping kalınlığının korunan oranı: nokta pirinç yüzeyine bundan fazla yaklaşmaz (pirince girmez, katman sırası korunur).")]
    [Range(0f, 1f)] public float contactKeepThickness = 0.15f;

    public Material DeformMaterial(Material source)
    {
        if (source == null || deformSourceMaterials == null || deformMaterials == null) return null;
        for (int i = 0; i < deformSourceMaterials.Length && i < deformMaterials.Length; i++)
            if (deformSourceMaterials[i] == source) return deformMaterials[i];
        return null;
    }

    public ToppingR1Entry Find(Ingredient ingredient)
    {
        if (ingredient == null) return null;
        foreach (ToppingR1Entry e in entries) if (e != null && e.ingredient == ingredient) return e;
        return null;
    }

    public ToppingR1Entry Find(string key)
    {
        foreach (ToppingR1Entry e in entries) if (e != null && e.key == key) return e;
        return null;
    }
}
