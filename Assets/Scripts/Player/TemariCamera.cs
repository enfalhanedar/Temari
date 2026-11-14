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
    [Tooltip("İleride Settings menüsündeki 'camera sensitivity' bu değeri değiştirecek.")]
    public float sensitivity = 2f;

    [Header("Çarpışma")]
    [SerializeField] LayerMask obstacleMask = ~0;
    [SerializeField] float collisionRadius = 0.25f;
    [SerializeField] float minDistance = 1f;

    float yaw;
    float pitch;
    readonly RaycastHit[] hits = new RaycastHit[8];

    void Start()
    {
        yaw = transform.eulerAngles.y;
        pitch = startPitch;
        SetCursorLocked(true);
    }

    void Update()
    {
        // Pause menüsü gelene kadar geçici: Esc fareyi serbest bırakır / tekrar kilitler.
        if (TemariInput.PausePressed) SetCursorLocked(Cursor.lockState != CursorLockMode.Locked);
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 look = TemariInput.Look;
            yaw += look.x * sensitivity;
            pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
        }

        Vector3 pivot = target.position + Vector3.up * pivotHeight;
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

        transform.SetPositionAndRotation(pivot + backward * d, rotation);
    }

    static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
