using UnityEngine;

/// <summary>
/// SE417 arenası: Nerikiri çiçeklerinin ve Dokukinoko mantarlarının yalnız görsel tepki ayarları.
/// Hiçbir değer oyuncuya kuvvet, hasar ya da yavaşlatma uygulamaz (zehir oynanışı ayrıca onaylanacak).
/// Değerler geçicidir; elle oyun testinden sonra ayarlanır.
/// </summary>
[CreateAssetMenu(fileName = "ArenaInteractiveProps", menuName = "Temari/SE417/Interactive Prop Settings")]
public class ArenaInteractivePropSettings : ScriptableObject
{
    [Header("Nerikiri (yalnız görsel; collider ve zıplama değişmez)")]
    [Tooltip("Top üstünde dururken kalıcı basıklık (0..1).")]
    [Range(0f, 0.3f)] public float nerikiriRestSquash = 0.04f;
    [Tooltip("İnişte en fazla ek basıklık (0..1); düşüş hızıyla ölçeklenir.")]
    [Range(0f, 0.4f)] public float nerikiriLandSquash = 0.12f;
    [Tooltip("Bu düşüş hızında (m/s) iniş basıklığı tam olur.")]
    [Min(0.1f)] public float nerikiriImpactSpeed = 9f;
    [Tooltip("Basıklıkta yana genişleme oranı (hacim hissi).")]
    [Range(0f, 1f)] public float nerikiriWiden = 0.45f;
    [Min(1f)] public float nerikiriStiffness = 120f;
    [Min(0f)] public float nerikiriDamping = 9f;

    [Header("Lotus platform ve yaprakları (NerikiriSquash, Lotus profili; yalnız görsel)")]
    [Range(0f, 0.3f)] public float lotusRestSquash = 0.03f;
    [Range(0f, 0.4f)] public float lotusLandSquash = 0.09f;
    [Min(0.1f)] public float lotusImpactSpeed = 9f;
    [Range(0f, 1f)] public float lotusWiden = 0.3f;
    [Min(1f)] public float lotusStiffness = 70f;
    [Tooltip("Nerikiri'den biraz daha düşük sönüm: suda yüzen yaprak gibi bir kez hafifçe salınır.")]
    [Min(0f)] public float lotusDamping = 6f;

    [Header("Dokukinoko zemini (Temari > SE417 > Interactive > Paint Dokukinoko Ground)")]
    [Tooltip("x, z (dünya), yarıçap (m), güç (0-1). Çekirdek toprak, çevresi ölçülü yosun.")]
    public Vector4[] dokukinokoGroundSpots = new Vector4[0];
    public string dokukinokoSoilLayer = "TL_V16_Soil";
    public string dokukinokoMossLayer = "TL_V16_Moss";
    [Range(0f, 1f)] public float dokukinokoSoilMax = 0.95f;
    [Range(0f, 1f)] public float dokukinokoMossMax = 0.4f;
    [Tooltip("Yosun halkasının dış yarıçapı, çekirdek yarıçapının katı.")]
    [Min(1f)] public float dokukinokoMossRing = 1.7f;
    [Tooltip("Kenar düzensizliği (yarıçapın oranı).")]
    [Range(0f, 0.5f)] public float dokukinokoEdgeNoise = 0.25f;

    [Header("Mochi: boyuta bağlı zıplama (ArenaMochiSizeTier)")]
    [Tooltip("Görselin yatay en büyük boyutu (m) eşikleri, küçükten büyüğe. Eşiğin altındaki ilk kademe kullanılır; " +
             "hiçbirinin altında değilse son çarpan. Küçük mochi (≈2.2 m) referanstır, çarpanı 1.")]
    public float[] mochiTierMaxSize = { 3.5f, 5.5f, 8f };
    [Tooltip("Kademe çarpanları (PropSettings.mochiBounceHeight ve mochiHeldBounceHeight ile çarpılır). " +
             "Eleman sayısı eşiklerden bir fazla olmalı.")]
    public float[] mochiTierHeightScale = { 1f, 1.35f, 1.7f, 2.1f };

    [Header("Dokukinoko: algılama (tetikleyici; katı collider yok)")]
    [Tooltip("Mantar kümesinin yarıçapına eklenen algılama payı (m).")]
    [Min(0f)] public float mushroomSensePadding = 0.9f;

    [Header("Dokukinoko: eğilme")]
    [Tooltip("Top yaklaşınca en fazla eğilme açısı (derece).")]
    [Range(0f, 60f)] public float mushroomBendAngle = 24f;
    [Tooltip("Bu yatay hızda (m/s) eğilme tam olur; yavaş yaklaşmada daha az eğilir.")]
    [Min(0.1f)] public float mushroomBendSpeed = 5f;
    [Min(1f)] public float mushroomBendStiffness = 60f;
    [Min(0f)] public float mushroomBendDamping = 7f;

    [Header("Dokukinoko: ezilme")]
    [Tooltip("Top üstünden geçerken en fazla basıklık (0..1).")]
    [Range(0f, 0.8f)] public float mushroomSquash = 0.45f;
    [Range(0f, 1f)] public float mushroomWiden = 0.35f;
    [Min(1f)] public float mushroomSquashStiffness = 90f;
    [Min(0f)] public float mushroomSquashDamping = 8f;

    [Header("Dokukinoko: devrilme (geçici)")]
    [Tooltip("Bu çarpma hızının (m/s) üstünde mantar geçici olarak devrilir. Normal en yüksek hız 9; boost, dash ve düşüşler aşar.")]
    [Min(0.1f)] public float mushroomToppleSpeed = 10.5f;
    [Range(0f, 90f)] public float mushroomToppleAngle = 78f;
    [Tooltip("Devrik kalma süresi (s); sonra yaylanarak doğrulur.")]
    [Min(0f)] public float mushroomToppleHold = 1.4f;
    [Tooltip("Devrilme ve doğrulma yayının sertliği.")]
    [Min(1f)] public float mushroomToppleStiffness = 30f;

    [Header("Dokukinoko: spor efekti (tek havuzlu parçacık sistemi)")]
    public Material sporeMaterial;
    public Color sporeColor = new Color(0.66f, 0.38f, 0.92f, 0.85f);
    [Min(0)] public int sporesOnTouch = 6;
    [Min(0)] public int sporesOnSquash = 14;
    [Min(0)] public int sporesOnTopple = 28;
    [Tooltip("Aynı mantardan iki spor patlaması arasında en az süre (s).")]
    [Min(0f)] public float sporeCooldown = 0.6f;
    [Min(16)] public int sporeMaxParticles = 320;

    [Header("Dokukinoko: zehir (GameplayEffect; boşsa zehir yok)")]
    [Tooltip("Mantar kümesine değince topa uygulanan efekt (süre, yığılma ve değerler tanımdadır). Boş = yalnız görsel.")]
    public GameplayEffectDefinition poisonEffect;
    [Tooltip("Efekt büyüklüğü. -1 = tanımdaki değer. İleride zorluk ayarı bu değeri verebilir.")]
    public float poisonMagnitude = -1f;
    [Tooltip("Top küme içindeyken efektin en sık yenilenme aralığı (s). Tüm kümeler tek kaydı ve tek zamanlayıcıyı paylaşır.")]
    [Min(0.1f)] public float poisonRefreshInterval = 1f;
    [Tooltip("Zehir yalnız gerçek temasta uygulanır: top, kümenin taban yarıçapı ve yüksekliğiyle tanımlı silindire bu pay " +
             "(m) içinde değince. Algılama küresi (mushroomSensePadding) yalnız eğilme ve spor içindir.")]
    [Min(0f)] public float poisonContactPadding = 0.05f;

    [Header("Dokukinoko: geçici sağırlaşma (yalnız ses)")]
    [Tooltip("Kapalıysa mantar teması sesi etkilemez.")]
    public bool muffleHearing = true;
    [Tooltip("Sağırlaşınca bütün seslerin düzeyi (1: kısılmaz).")]
    [Range(0f, 1f)] public float muffleVolume = 0.45f;
    [Tooltip("Sağırlaşınca duyulan en yüksek frekans (Hz). Düşük değer daha boğuk.")]
    [Range(200f, 22000f)] public float muffleCutoff = 900f;
    [Tooltip("Son temastan sonra tam sağırlık süresi (s).")]
    [Min(0f)] public float muffleHold = 2f;
    [Tooltip("Boğulma ve geri açılma süresi (s).")]
    public Vector2 muffleFade = new Vector2(0.2f, 1.8f);
}
