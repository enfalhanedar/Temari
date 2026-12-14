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
        if (shouldLock != (Cursor.lockState == CursorLockMode.Locked)) SetCursorLocked(shouldLock);
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = TemariInput.Look;
            float s = sensitivity * GameSettings.CameraSensitivity;      // ayarlar menüsündeki çarpan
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
        smoothPivot = followSmoothTime > 0f
            ? Vector3.SmoothDamp(smoothPivot, targetPivot, ref pivotVelocity, followSmoothTime)
            : targetPivot;
        Vector3 pivot = smoothPivot;

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 backward = rotation * Vector3.back;

        float d = distance;
        int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, backward, hits, distance,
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

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
