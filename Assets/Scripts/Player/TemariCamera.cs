using UnityEngine;

/// <summary>
/// Temari'yi arkadan ve yukarıdan takip eden üçüncü şahıs kamera (GDD slayt 3).
/// Fare ile döner; araya duvar ya da platform girerse içine girmek yerine yaklaşır
/// (GDD slayt 16'daki "camera clips into platforms" riski).
/// Main Camera objesine eklenir.
/// </summary>
public class TemariCamera : MonoBehaviour
{
    [SerializeField] Transform target;

    [Header("Konum")]
    [Tooltip("Topa uzaklık (m).")]
    [SerializeField] float distance = 6f;
    [Tooltip("Kameranın baktığı nokta topun ne kadar üstünde (m).")]
    [SerializeField] float pivotHeight = 1f;
    [Tooltip("Başlangıçtaki yukarıdan bakış açısı (derece).")]
    [SerializeField] float startPitch = 25f;
    [SerializeField] float minPitch = 5f;
    [SerializeField] float maxPitch = 65f;

    [Header("Fare")]
    [Tooltip("Temel hassasiyet. Ayarlar menüsündeki Camera Sensitivity bunun çarpanıdır (GameSettings).")]
    public float sensitivity = 2f;

    [Header("Çarpışma")]
    [SerializeField] LayerMask obstacleMask = ~0;
    [SerializeField] float collisionRadius = 0.25f;
    [SerializeField] float minDistance = 1f;

    [Header("Yumuşatma")]
    [Tooltip("Takip gecikmesi (s). Savrulma ve sert inişlerde kamera sarsılmasın. 0 = doğrudan takip.")]
    [SerializeField] float followSmoothTime = 0.06f;
    [Tooltip("Engelden kurtulunca kameranın normal uzaklığa dönme hızı (m/s). Yaklaşma her zaman anlıktır.")]
    [SerializeField] float distanceRecoverSpeed = 6f;

    // Challenge arenası (ConfigureFollow ile açılır; varsayılan kapalı, diğer levellerde davranış aynı).
    float verticalSmoothTime = -1f;     // < 0: dikeyde de followSmoothTime
    float maxVerticalLag = 1.5f;
    float speedPullback;                // hızlıyken kameranın ek uzaklığı (m)
    float pullbackStartSpeed = 9f, pullbackFullSpeed = 20f;
    float fallSmoothTime = -1f;         // < 0: düşerken de verticalSmoothTime
    bool softVerticalLimit;             // gecikme sınırına sert yerine yumuşakça yaklaş
    float pivotVelocityY;
    Rigidbody targetBody;

    /// <summary>
    /// Geniş yörünge ve engel/zemin davranışı (SE417 arenası, ConfigureOrbit ile açılır). Atanmazsa davranış orijinaldir.
    /// Değerler Inspector'da ArenaPlayerSettings → Camera Orbit altındadır.
    /// </summary>
    [System.Serializable]
    public class OrbitOptions
    {
        [Tooltip("En düşük bakış açısı (derece). Negatif = kamera topun altına iner, yukarı bakılır.")]
        [Range(-80f, 30f)] public float minPitch = -40f;
        [Tooltip("En yüksek bakış açısı (derece). 90'a yaklaştıkça kamera tepeden bakar.")]
        [Range(30f, 89f)] public float maxPitch = 82f;
        [Tooltip("Bu açının altında kamera topa yaklaşır (yukarı bakarken zemine girmesin).")]
        [Range(-30f, 30f)] public float lowPitchStart = 8f;
        [Tooltip("minPitch'te uzaklık çarpanı (1 = yaklaşmaz).")]
        [Range(0.2f, 1f)] public float lowPitchDistanceScale = 0.45f;
        [Tooltip("minPitch'te bakış noktasının ek yüksekliği (m); yukarı bakarken top görüşü kapatmasın.")]
        [Min(0f)] public float lowPitchPivotLift = 0.5f;
        [Tooltip("maxPitch'te uzaklık çarpanı (tepeden bakarken biraz uzaklaşma).")]
        [Range(0.8f, 1.5f)] public float highPitchDistanceScale = 1.1f;
        [Tooltip("Fare girdisi yumuşatma (s). 0 = doğrudan.")]
        [Range(0f, 0.15f)] public float lookSmoothTime = 0.03f;
        [Tooltip("Ayarlardaki Invert Y uygulanır mı?")]
        public bool honorInvertY = true;

        [Header("Engel ve zemin")]
        [Tooltip("Çarpışma küresi yarıçapı (m). Near plane'in yarı köşegeninden küçükse o kullanılır.")]
        [Min(0.05f)] public float collisionRadius = 0.3f;
        [Tooltip("Kameranın altındaki yüzeyden en az yüksekliği (m). Zemine girmeyi önler. 0 = kapalı.")]
        [Min(0f)] public float groundClearance = 0.4f;
        [Tooltip("Engel kalkınca normal uzaklığa dönmeden önce bekleme (s). Engelin önünden geçerken gidip gelmeyi önler.")]
        [Min(0f)] public float recoverDelay = 0.2f;
        [Tooltip("Normal uzaklığa dönüş yumuşatması (s). Yaklaşma her zaman anlıktır (geometrinin içine girmez).")]
        [Min(0.01f)] public float recoverSmoothTime = 0.35f;
        [Tooltip("Kinematik olmayan Rigidbody'ler (wasabi, karides, kutular) engel sayılmaz; önünden düşman geçince kamera sıçramaz.")]
        public bool ignoreDynamicBodies = true;
    }

    OrbitOptions orbit;
    float recoverHold;
    float distanceVelocity;
    Vector2 smoothLook, lookVelocity;

    float yaw;
    float pitch;
    Vector3 smoothPivot;
    Vector3 pivotVelocity;
    float currentDistance;
    bool initialized;
    readonly RaycastHit[] hits = new RaycastHit[8];

    /// <summary>Level'e özel kamera mesafesi (ör. SE417 arenası). Çağrılmazsa Inspector değerleri kullanılır.</summary>
    public void Configure(float newDistance, float newPivotHeight)
    {
        distance = Mathf.Max(minDistance, newDistance);
        pivotHeight = newPivotHeight;
    }

    /// <summary>
    /// Havada akıcı takip (SE417 arenası): dikey takip ayrı yumuşatılır (çift zıplama ve mochi sekişinde kamera
    /// sarsılmaz; gecikme maxLag ile sınırlı) ve top hızlandıkça kamera biraz geri çekilir.
    /// </summary>
    public void ConfigureFollow(float verticalSmooth, float maxLag, float pullback, float pullbackStart, float pullbackFull)
    {
        verticalSmoothTime = verticalSmooth;
        maxVerticalLag = Mathf.Max(0.1f, maxLag);
        speedPullback = Mathf.Max(0f, pullback);
        pullbackStartSpeed = pullbackStart;
        pullbackFullSpeed = Mathf.Max(pullbackStart + 0.1f, pullbackFull);
    }

    /// <summary>
    /// Dikey takip ayrıntısı (SE417 arenası; ConfigureFollow ile birlikte). fallSmooth: top düşerken dikey yumuşatma (s),
    /// &lt; 0 = yükselişle aynı. Daha kısa olursa düşen top ekranın altına kaymaz. softLimit: gecikme maxLag'e sert kesilmek
    /// yerine yumuşakça yaklaşır (kamera hızında ani kırılma olmaz).
    /// </summary>
    public void ConfigureVerticalFollow(float fallSmooth, bool softLimit)
    {
        fallSmoothTime = fallSmooth;
        softVerticalLimit = softLimit;
    }

    /// <summary>
    /// Geniş dikey yörünge, yumuşak uzaklık dönüşü ve zemin koruması (SE417 arenası). Çağrılmazsa Inspector değerleri
    /// ve orijinal davranış geçerlidir (Level01, Level02).
    /// </summary>
    public void ConfigureOrbit(OrbitOptions options)
    {
        orbit = options;
        if (orbit == null) return;
        minPitch = orbit.minPitch;
        maxPitch = Mathf.Max(orbit.minPitch + 1f, orbit.maxPitch);
        startPitch = Mathf.Clamp(startPitch, minPitch, maxPitch);
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    /// <summary>Yumuşatma geçmişini siler; kamera bir sonraki karede hedefin arkasına anında yerleşir (oturum başı, respawn).</summary>
    public void Snap()
    {
        initialized = false;
        pivotVelocity = Vector3.zero;
        pivotVelocityY = distanceVelocity = recoverHold = 0f;
        smoothLook = lookVelocity = Vector2.zero;
    }

    void Start()
    {
        yaw = transform.eulerAngles.y;
        pitch = startPitch;
        SetCursorLocked(true);
    }

    void Update()
    {
        // Fare yalnızca oynanırken kilitli: pause, sonuç ve hazır ekranlarında menüler için serbest kalır.
        GameManager game = GameManager.Instance;
        bool shouldLock = game == null || (game.State == GameState.Playing && !game.IsPaused);
        // İsteğe bağlı (Yardım sistemi açar): Alt basılıyken imleç serbest, bakış durur, sol tık atış değildir.
        bool uiCursor = AllowCursorHold && shouldLock && TemariInput.CursorHeld;
        TemariInput.UiCursor = uiCursor;
        if (uiCursor) shouldLock = false;
        if (shouldLock != (Cursor.lockState == CursorLockMode.Locked)) SetCursorLocked(shouldLock);
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = TemariInput.Look;
            if (orbit != null)
            {
                if (orbit.honorInvertY && GameSettings.InvertY) look.y = -look.y;
                if (orbit.lookSmoothTime > 0f && Time.unscaledDeltaTime > 0f)
                {
                    smoothLook = Vector2.SmoothDamp(smoothLook, look, ref lookVelocity, orbit.lookSmoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
                    look = smoothLook;
                }
            }
            float s =sensitivity * GameSettings.CameraSensitivity;      // ayarlar menüsündeki çarpan
            yaw += look.x * s;
            pitch = Mathf.Clamp(pitch - look.y * s, minPitch, maxPitch);
        }

        Vector3 targetPivot = target.position + Vector3.up * pivotHeight;
        if (!initialized)
        {
            smoothPivot = targetPivot;
            currentDistance = distance;
            initialized = true;
        }
        // Respawn gibi büyük sıçramalarda yumuşatma yapılmaz.
        if ((targetPivot - smoothPivot).sqrMagnitude > 100f) smoothPivot = targetPivot;
        float previousY = smoothPivot.y;
        smoothPivot = followSmoothTime > 0f
            ? Vector3.SmoothDamp(smoothPivot, targetPivot, ref pivotVelocity, followSmoothTime)
            : targetPivot;
        if (verticalSmoothTime >= 0f)
        {
            bool falling = targetBody != null ? targetBody.velocity.y < 0f : targetPivot.y < previousY;
            float smooth = falling && fallSmoothTime >= 0f ? fallSmoothTime : verticalSmoothTime;
            // Donuk karede (Time.deltaTime 0) SmoothDamp zaten previousY döndürür; ama hedefle tam eşitse hızı 0/0 = NaN
            // yazar ve bir sonraki karede kamera yüksekliği NaN olur (sahne yüklenip oyun Ready/Lost'ta ya da giriş kartı açıkken).
            float y = Time.deltaTime > 0f ? Mathf.SmoothDamp(previousY, targetPivot.y, ref pivotVelocityY, smooth) : previousY;
            if (softVerticalLimit)
            {
                // Gecikme maxLag'e asimptotik yaklaşır (tanh); sert kesme yok. Kamera hızı yeni konuma eşitlenir.
                float lag = y - targetPivot.y;
                float soft = maxVerticalLag * (float)System.Math.Tanh(lag / maxVerticalLag);
                if (Mathf.Abs(soft - lag) > 0.0005f)
                {
                    y = targetPivot.y + soft;
                    if (Time.deltaTime > 0f) pivotVelocityY = (y - previousY) / Time.deltaTime;
                }
                smoothPivot.y = y;
            }
            else smoothPivot.y = Mathf.Clamp(y, targetPivot.y - maxVerticalLag, targetPivot.y + maxVerticalLag);
        }
        Vector3 pivot = smoothPivot;
        if (orbit != null) { OrbitPlace(pivot); return; }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 backward = rotation * Vector3.back;

        float wanted = distance;
        if (speedPullback > 0f)
        {
            if (targetBody == null) targetBody = target.GetComponent<Rigidbody>();
            if (targetBody != null)
            {
                Vector3 v = targetBody.velocity;
                float speed = new Vector2(v.x, v.z).magnitude;
                wanted += speedPullback * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pullbackStartSpeed, pullbackFullSpeed, speed));
            }
        }

        float d = wanted;
        int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, backward, hits, wanted,
                                               obstacleMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            // Topun kendisini engel sayma.
            if (hits[i].transform == target || hits[i].transform.IsChildOf(target)) continue;
            if (hits[i].distance < d) d = hits[i].distance;
        }
        d = Mathf.Max(d, minDistance);

        // Engel varsa hemen yaklaş (duvarın içine girmesin); engel kalkınca yavaşça geri çekil (sıçramasın).
        currentDistance = d < currentDistance
            ? d
            : Mathf.MoveTowards(currentDistance, d, distanceRecoverSpeed * Time.unscaledDeltaTime);

        transform.SetPositionAndRotation(pivot + backward * currentDistance, rotation);
    }

    // ------------------------------------------------------------------ geniş yörünge (SE417)

    void OrbitPlace(Vector3 pivot)
    {
        // Yukarı bakarken (düşük açı) kamera topa yaklaşır ve bakış noktası hafifçe yükselir; tepeden bakarken biraz uzaklaşır.
        float low = pitch < orbit.lowPitchStart ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(orbit.lowPitchStart, minPitch, pitch)) : 0f;
        float high = pitch > orbit.lowPitchStart ? Mathf.InverseLerp(orbit.lowPitchStart, maxPitch, pitch) : 0f;
        pivot += Vector3.up * (orbit.lowPitchPivotLift * low);

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 backward = rotation * Vector3.back;

        float wanted = distance * Mathf.Lerp(1f, orbit.lowPitchDistanceScale, low) * Mathf.Lerp(1f, orbit.highPitchDistanceScale, high);
        if (speedPullback > 0f)
        {
            if (targetBody == null) targetBody = target.GetComponent<Rigidbody>();
            if (targetBody != null)
            {
                Vector3 v = targetBody.velocity;
                float speed = new Vector2(v.x, v.z).magnitude;
                wanted += speedPullback * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(pullbackStartSpeed, pullbackFullSpeed, speed));
            }
        }

        // Küre en az near plane'in yarı köşegeni kadar: kamera yüzeye yaklaşınca near plane geometriyi kesmez.
        float radius = orbit.collisionRadius;
        if (cachedCamera == null) cachedCamera = GetComponent<Camera>();
        if (cachedCamera != null)
        {
            float halfH = cachedCamera.nearClipPlane * Mathf.Tan(cachedCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            radius = Mathf.Max(radius, new Vector3(halfH * cachedCamera.aspect, halfH, cachedCamera.nearClipPlane).magnitude);
        }

        float hard = Mathf.Max(ObstacleDistance(pivot, backward, wanted, radius), Mathf.Min(minDistance, wanted));

        // Yaklaşma anlık (geometrinin içine girmez); uzaklaşma kısa beklemeden sonra yumuşak.
        float dt = Time.unscaledDeltaTime;
        if (hard < currentDistance - 0.001f)
        {
            currentDistance = hard;
            distanceVelocity = 0f;
            recoverHold = orbit.recoverDelay;
        }
        else if (recoverHold > 0f) recoverHold -= dt;
        else if (dt > 0f)
            currentDistance = Mathf.Min(hard, Mathf.SmoothDamp(currentDistance, hard, ref distanceVelocity, orbit.recoverSmoothTime, Mathf.Infinity, dt));

        Vector3 position = pivot + backward * currentDistance;

        // Zemin koruması: kameranın altındaki yüzeyden en az groundClearance yukarıda kalır; kalkınca topa bakacak şekilde döner.
        if (orbit.groundClearance > 0f)
        {
            Vector3 from = new Vector3(position.x, Mathf.Max(position.y, pivot.y) + 0.5f, position.z);
            float length = from.y - position.y + orbit.groundClearance;
            float floor = float.NegativeInfinity;
            int count = Physics.SphereCastNonAlloc(from, radius * 0.5f, Vector3.down, hits, length, obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance <= 0f || Ignored(hits[i])) continue;     // başlangıçta içindeydi: tavan ya da çatı, zemin değil
                floor = Mathf.Max(floor, hits[i].point.y + orbit.groundClearance);
            }
            if (position.y < floor)
            {
                position.y = floor;
                Vector3 look = pivot - position;
                if (look.sqrMagnitude > 0.0001f) rotation = Quaternion.LookRotation(look, Vector3.up);
            }
        }

        transform.SetPositionAndRotation(position, rotation);
    }

    Camera cachedCamera;

    float ObstacleDistance(Vector3 pivot, Vector3 backward, float wanted, float radius)
    {
        float d = wanted;
        int count = Physics.SphereCastNonAlloc(pivot, radius, backward, hits, wanted, obstacleMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            // distance 0: küre başlangıçta bir yüzeyin içindeydi; böyle bir yüzey kamerayı topa yapıştırmasın.
            if (hits[i].distance <= 0f || Ignored(hits[i])) continue;
            if (hits[i].distance < d) d = hits[i].distance;
        }
        return d;
    }

    bool Ignored(RaycastHit hit)
    {
        if (hit.transform == target || hit.transform.IsChildOf(target)) return true;
        return orbit != null && orbit.ignoreDynamicBodies && hit.rigidbody != null && !hit.rigidbody.isKinematic;
    }

    /// <summary>
    /// Açıksa oyun sırasında Sol Alt basılı tutulunca imleç serbest kalır (HUD'daki Yardım butonu için).
    /// Varsayılan kapalı; yalnız Yardım kuran level (Challenge) açar, sahne değişince sıfırlanır.
    /// </summary>
    public static bool AllowCursorHold;

    void OnDestroy()
    {
        AllowCursorHold = false;
        TemariInput.UiCursor = false;
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
