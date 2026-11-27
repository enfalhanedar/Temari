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

    [Header("Squash & stretch (uçuş)")]
    [Tooltip("Fırlarken basılma süresi (s).")]
    [Min(0.01f)] public float launchSquashSeconds = 0.08f;
    [Tooltip("Fırlarken ne kadar basılır (0.35 = gidiş yönünde %35 kısalır).")]
    [Range(0f, 0.8f)] public float launchSquash = 0.35f;
    [Tooltip("Hız başına gidiş yönünde uzama (1 m/s için).")]
    [Range(0f, 0.1f)] public float stretchPerSpeed = 0.035f;
    [Tooltip("En fazla uzama (1.5 = %50 uzun). Hacim korunur: uzadıkça incelir.")]
    [Range(1f, 2.5f)] public float maxStretch = 1.5f;
    [Tooltip("Havada jöle gibi titreme miktarı ve hızı; zamanla söner.")]
    [Range(0f, 0.3f)] public float wobbleAmount = 0.08f;
    [Min(0f)] public float wobbleFrequency = 26f;

    [Header("Yapışma")]
    [Tooltip("Yüzeye yapışan lekenin kalma süresi (s).")]
    [Min(0.5f)] public float splatSeconds = 6f;
    [Tooltip("Lekenin çapı, topak yarıçapının katı olarak.")]
    [Min(1f)] public float splatSize = 5f;
    [Tooltip("Canlıya yapışan lekenin boyut çarpanı. Canlının üzerinde yavaşlatma süresi kadar kalır.")]
    [Range(0.2f, 1f)] public float targetSplatScale = 0.6f;
    [Tooltip("Lekenin yayılıp jöle gibi oturma süresi (s).")]
    [Min(0.05f)] public float splatSettleSeconds = 0.35f;
    [Tooltip("Aynı anda en fazla leke; fazlası en eskisinden başlayarak kalkar.")]
    [Min(1)] public int maxSplats = 10;

    [Header("Canlıya yapışan pirinç kütlesi")]
    [Tooltip("Kütlenin çapı, topak yarıçapının katı olarak (ezilip yayılmış top: topun çapından büyük).")]
    [Min(1f)] public float clingSize = 3.4f;
    [Tooltip("Kütlenin ortadaki kalınlığı, çapının oranı olarak.")]
    [Range(0.05f, 0.6f)] public float clingThickness = 0.3f;
    [Tooltip("Kütlenin üstüne serpilen pirinç tanesi sayısı.")]
    [Range(0, 40)] public int clingGrains = 18;
    [Tooltip("Kütlenin çarpınca ezilip yaylanarak oturma süresi (s).")]
    [Min(0.05f)] public float clingImpactSeconds = 0.25f;
    [Tooltip("Etki bitince kütlenin küçülüp kaybolma süresi (s).")]
    [Min(0.05f)] public float clingVanishSeconds = 0.3f;

    [Header("Yapışkan birikinti (zemindeki leke)")]
    [Tooltip("Yüzey bu kadar yatay ise (normal.y) leke birikinti olur ve üstünden geçen düşmanları yavaşlatır.")]
    [Range(0f, 1f)] public float puddleMinUpDot = 0.6f;
    [Tooltip("Birikintinin etki yarıçapı (m).")]
    [Min(0.1f)] public float puddleRadius = 0.9f;
    [Tooltip("Birikintideki düşmanın hız çarpanı. Temari etkilenmez.")]
    [Range(0f, 1f)] public float puddleSlowMultiplier = 0.6f;
    [Tooltip("Birikintiden çıktıktan sonra yavaşlığın sürdüğü süre (s).")]
    [Min(0.05f)] public float puddleSlowLinger = 0.4f;

    [Header("Karides")]
    [Tooltip("İki isabet bu süre (s) içinde gelirse karides yapışıp kalır.")]
    [Min(0.1f)] public float glueWindow = 2.5f;
    [Tooltip("Karidesin yapışık kaldığı süre (s). Havadaysa inince başlar.")]
    [Min(0.1f)] public float glueSeconds = 1.5f;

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
