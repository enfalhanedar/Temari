using UnityEngine;

/// <summary>
/// Etkileşimli ana menü ortamının bütün sayısal ayarları. Yalnız MenuEnvironment prefab'ı (MainMenu ve
/// SE417_MainMenu) kullanır; oynanış ayarlarından bağımsızdır.
/// </summary>
[CreateAssetMenu(fileName = "MenuPlayground", menuName = "Temari/Menu Playground Settings")]
public class MenuPlaygroundSettings : ScriptableObject
{
    [Header("Temari")]
    [Tooltip("İlk Temari'nin yukarıdan düşme gecikmesi ve sonraki düşüşlerin aralığı (s).")]
    public float firstDropDelay = 2.5f;
    public Vector2 dropInterval = new Vector2(5f, 9f);
    [Tooltip("Sahnede bundan az Temari varsa düşüşler sıklaşır.")]
    public int minActive = 6;
    [Tooltip("Düşüş alanı: x aralığı, yükseklik, z aralığı (oyun alanı uzayı).")]
    public Vector2 dropX = new Vector2(-1f, 6f);
    public float dropHeight = 9f;
    public Vector2 dropZ = new Vector2(-1.5f, 2.5f);
    [Tooltip("Duran bir Temari'ye ara sıra verilen yumuşak yuvarlanma hızı (m/s) ve aralığı (s).")]
    public Vector2 nudgeSpeed = new Vector2(1.2f, 2.4f);
    public Vector2 nudgeInterval = new Vector2(2f, 4.5f);
    [Tooltip("Boş Temari yokken en eski Temari bu hızla kadrajın dışına yuvarlanır (m/s).")]
    public float leaveSpeed = 4.5f;
    [Tooltip("Kadrajın bu kadar dışına çıkan (ekran genişliği oranı) ya da bu yüksekliğin altına düşen Temari geri dönüşüme girer.")]
    public float recycleViewportMargin = 0.3f;
    public float recycleBelow = -5f;

    [Header("Kameraya yakınlık (duvar yok)")]
    [Tooltip("Temari bu derinliğin (z, oyun alanı uzayı) önüne yuvarlanınca zemin çok hafif eğimliymiş gibi yavaşça geri gelir.")]
    public float frontSoftZ = -4.4f;
    [Tooltip("Geri çekme ivmesi (m/s², metre başına) ve öne doğru hızın sönümü (1/s).")]
    public float frontPull = 6f;
    public float frontDamping = 2.5f;

    [Header("Tutma ve fırlatma")]
    [Tooltip("Tutulan Temari'nin imlece yaklaşma sertliği (1/s) ve en yüksek hızı (m/s).")]
    public float grabStiffness = 14f;
    public float grabMaxSpeed = 22f;
    [Tooltip("Bırakınca korunan hızın üst sınırı (m/s).")]
    public float throwMaxSpeed = 13f;
    [Tooltip("Tutulan Temari'nin gidebileceği derinlik aralığı (z).")]
    public Vector2 grabZ = new Vector2(-4f, 4f);

    [Header("Yumuşak görünüm (yalnız görsel)")]
    public float squashPerSpeed = 0.035f;
    public float maxSquash = 0.28f;
    [Tooltip("Yay sertliği ve sönümü: küçük sönüm daha çok titreşir.")]
    public float squashStiffness = 260f;
    public float squashDamping = 15f;
    [Tooltip("Havada hızla uzama: m/s başına oran ve üst sınır.")]
    public float stretchPerSpeed = 0.012f;
    public float maxStretch = 0.12f;

    [Header("Karides")]
    [Tooltip("Dönüşün yumuşaklığı (s): kaçarken ve sakinken. Gövde her zaman gittiği yöne döner.")]
    public float shrimpFleeTurnSeconds = 0.09f;
    public float shrimpIdleTurnSeconds = 0.28f;
    [Tooltip("Sakin zıplamada yönün en fazla değişimi (derece).")]
    public float shrimpWanderDegrees = 110f;
    [Tooltip("Sakin zıplama mesafesi (m).")]
    public float shrimpWanderDistance = 0.35f;
    [Tooltip("İmleç ışını karidese bu kadar yaklaşınca kaçar (m).")]
    public float shrimpFleeRadius = 2.4f;
    public float shrimpHopDistance = 1.5f;
    public float shrimpHopHeight = 0.75f;
    public float shrimpHopSeconds = 0.36f;
    [Tooltip("Kaçmazken neşeli küçük zıplamaların aralığı (s).")]
    public Vector2 shrimpIdleHop = new Vector2(1.8f, 4f);
    [Tooltip("Karidesin dolaştığı alan (merkez x, z; yarı boyut x, z).")]
    public Vector4 shrimpArea = new Vector4(2.6f, 1f, 4.2f, 2f);

    [Header("Wasabi")]
    public float wasabiSpeed = 1.1f;
    public float wasabiHopHeight = 0.16f;
    public float wasabiHopsPerSecond = 2.2f;
    public float wasabiSquash = 0.12f;
    public Vector2 wasabiPause = new Vector2(1.2f, 3f);
    public Vector4 wasabiArea = new Vector4(5f, 3.6f, 3f, 1.1f);

    [Header("Grafik kalitesi")]
    [Tooltip("Alan derinliği bu Quality kademesinin altında kapanır (0 Very Low … 5 Ultra).")]
    public int depthOfFieldMinQuality = 2;

    [Header("Kamera")]
    [Tooltip("Sürekli yavaş süzülme: genlik (m; sağ, yukarı, ileri) ve süreler (s).")]
    public Vector3 cameraDrift = new Vector3(0.9f, 0.22f, 0.45f);
    public Vector3 cameraDriftSeconds = new Vector3(26f, 17f, 34f);
    [Tooltip("Bakış noktasının süzülmeyi izleme oranı: küçükse paralaks artar.")]
    [Range(0f, 1f)] public float cameraTargetFollow = 0.35f;
    [Tooltip("İmlece göre çok hafif paralaks (m).")]
    public float cameraPointerParallax = 0.18f;
}
