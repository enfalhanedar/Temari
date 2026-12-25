using UnityEngine;

/// <summary>
/// SE417 R1 malzeme pickup'larının görünüm ayarı (yalnız pickup prefab'ları; Temari üstündeki topping'ler değişmez).
/// - Model: Star Mochi gibi hafif kendi ışığıyla parlar (pickup'a özel materyal kopyalarında albedo dokusu emisyon olarak da kullanılır).
/// - Kabarcık: nadirlik renginde (ChallengeIngredientScores) parlak kenar, saydam iç (Temari/PickupBubble).
/// Uygulama: Temari > SE417 > Toppings > Apply Pickup Glow.
/// </summary>
[CreateAssetMenu(menuName = "Temari/SE417/Pickup Look Settings", fileName = "ArenaPickupLook")]
public class ArenaPickupLookSettings : ScriptableObject
{
    [Tooltip("Bu araca hiç dokunulmayan pickup'lar (prefab adındaki anahtar). Karides kaçan, canlı bir toplanabilirdir " +
             "(Prefabs/Pickups/Pickup_Shrimp); kabarcık görünümü almaz.")]
    public string[] excludedKeys = { "Shrimp" };

    [Header("Model")]
    [Tooltip("Emisyon gücü (doğrusal). Dokulu materyalde emisyon = doku × bu değer; dokusuzda renk × bu değer. " +
             "Yüksek değer bloom ve soluk görünüm yapar.")]
    [Range(0f, 1.5f)] public float emissionStrength = 0.8f;

    [Tooltip("Kapalıysa pickup'ların zemindeki nabız halkası gösterilmez (PickupBeacon.showGroundRing).")]
    public bool showGroundRing = false;
    [Tooltip("Kapalıysa zemini aydınlatan nokta ışık kurulmaz (PickupBeacon.showLight).")]
    public bool showGroundLight = false;
    [Tooltip("Kapalıysa pickup'ın kabarcık ve model renderer'ları gölge düşürmez (gölge haritası maliyeti; saydam kabarcığın " +
             "gölgesi zaten okunmaz). Gölge almaya devam ederler.")]
    public bool castShadows = false;

    [Header("Model boyutu (kabarcık boyutu ve collider değişmez)")]
    [Tooltip("Modelin en uzak noktasının kabarcık merkezine uzaklığı / kabarcık yarıçapı. 1 = kabarcığa değer.")]
    [Range(0.5f, 1f)] public float modelFill = 0.95f;
    [System.Serializable]
    public class ModelOverride
    {
        [Tooltip("Prefab adındaki malzeme anahtarı, ör. Kinpaku (Pickup_R1_Kinpaku).")]
        public string key;
        [Range(0.5f, 1f)] public float fill = 0.99f;
        [Tooltip("Modelin X eğimi (derece). Prefab varsayılanı -20.")]
        public float tiltX = -20f;
    }
    public ModelOverride[] modelOverrides = new ModelOverride[0];

    [Header("Kabarcık (nadirlik rengi)")]
    [Tooltip("Kapalıysa kabarcık eski M_Bubble'da kalır.")]
    public bool tintBubbles = true;
    [Tooltip("Nadirlik renkleri buradan okunur.")]
    public ChallengeIngredientScores rarityColors;
    [Tooltip("Kenar renginin doygunluk çarpanı (HUD renkleri değişmez; yalnız kabarcık).")]
    [Range(1f, 3f)] public float rimSaturationBoost = 1.7f;
    [Tooltip("Kenar doygunluğunun alt ve üst sınırı (fildişi gibi soluk renkler de ayırt edilsin, hiçbiri neon olmasın).")]
    [Range(0f, 1f)] public float rimSaturationMin = 0.25f;
    [Range(0f, 1f)] public float rimSaturationMax = 0.88f;
    [Tooltip("İç rengin nadirlik rengine yakınlığı (0 = beyaz, 1 = tam renk).")]
    [Range(0f, 1f)] public float interiorTint = 0.35f;
    [Tooltip("İç saydamlık (M_Bubble 0.2). Düşük değer malzemeyi görünür tutar.")]
    [Range(0f, 0.5f)] public float interiorAlpha = 0.08f;
    [Tooltip("Kenarın inceliği; yüksek değer ince kenar.")]
    [Range(0.5f, 8f)] public float rimPower = 2.6f;
    [Range(0f, 1f)] public float rimAlpha = 0.55f;
    [Tooltip("Kenarın kendi ışığı. Yüksek değer bloom yapar.")]
    [Range(0f, 2f)] public float rimEmission = 0.55f;
}
