using UnityEngine;

/// <summary>
/// Karidesin görsel animasyonu: gövdeyi menteþelerinden büker, zýplama yayýný çizer, antenleri sallar.
/// Oynanýþa dokunmaz; yalnýzca model alt objesini ve parçalarýný hareket ettirir.
/// Durumu FleeingShrimp'ten okur. Parçalarý adlarýyla bulur: Head, Seg_1..Seg_5, Tail, Antenna_L/R.
/// Karides prefab'ýnýn köküne eklenir.
/// </summary>
[RequireComponent(typeof(FleeingShrimp))]
public class ShrimpHopAnimator : MonoBehaviour
{
    [SerializeField] ShrimpSettings settings;
    [Tooltip("Model objesi (PickupShrimp). Boþ býrakýlýrsa ilk alt obje kullanýlýr.")]
    [SerializeField] Transform model;
    [Tooltip("Gövde içe deðil dýþa bükülüyorsa iþaretle.")]
    [SerializeField] bool invertBend;
    [Tooltip("Poz deðiþimlerinin yumuþaklýðý. Büyüdükçe daha keskin.")]
    [SerializeField] float sharpness = 28f;

    FleeingShrimp shrimp;
    Transform head, tail, antennaLeft, antennaRight;
    Transform[] segments;
    Quaternion headRest, tailRest, antennaLeftRest, antennaRightRest;
    Quaternion[] segmentRest;
    Vector3 modelRestPosition;

    float joint, tailAngle, pitch, height, antenna;

    void Awake()
    {
        shrimp = GetComponent<FleeingShrimp>();
        if (model == null && transform.childCount > 0) model = transform.GetChild(0);
        if (settings == null || model == null)
        {
            Debug.LogError("ShrimpHopAnimator: Settings ya da Model alaný boþ.", this);
            enabled = false;
            return;
        }

        head = Find("Head");
        tail = Find("Tail");
        antennaLeft = Find("Antenna_L");
        antennaRight = Find("Antenna_R");

        var found = new System.Collections.Generic.List<Transform>();
        for (int i = 1; ; i++)
        {
            Transform segment = Find("Seg_" + i);
            if (segment == null) break;
            found.Add(segment);
        }
        segments = found.ToArray();

        if (head == null || tail == null || segments.Length == 0)
        {
            Debug.LogError("ShrimpHopAnimator: Head, Seg_1.. ya da Tail parçalarý modelde bulunamadý.", this);
            enabled = false;
            return;
        }

        headRest = head.localRotation;
        tailRest = tail.localRotation;
        if (antennaLeft != null) antennaLeftRest = antennaLeft.localRotation;
        if (antennaRight != null) antennaRightRest = antennaRight.localRotation;
        segmentRest = new Quaternion[segments.Length];
        for (int i = 0; i < segments.Length; i++) segmentRest[i] = segments[i].localRotation;
        modelRestPosition = model.localPosition;

        pitch = settings.idlePitchDegrees;
    }

    void LateUpdate()
    {
        // Hedef poz, karidesin durumundan ve o durumdaki ilerlemesinden hesaplanýr.
        float targetJoint = 0f, targetTail = 0f, targetPitch = settings.idlePitchDegrees;
        float targetHeight = 0f, targetAntenna = 0f;
        float p = Mathf.Clamp01(shrimp.Phase01);

        if (shrimp.State == ShrimpHopState.Curling)
        {
            float e = Ease(0f, 1f, p);
            targetJoint = settings.curlJointDegrees * e;
            targetTail = settings.curlTailDegrees * e;
            targetPitch = Mathf.Lerp(settings.idlePitchDegrees, settings.curlPitchDegrees, e);
            targetHeight = -settings.curlSink * e;
        }
        else if (shrimp.State == ShrimpHopState.Airborne)
        {
            float snap = Ease(0f, 0.3f, p);      // kývrýktan gergine: hýzlý açýlma
            float settle = Ease(0.6f, 1f, p);    // iniþe doðru yeniden toparlanma
            targetJoint = Mathf.Lerp(Mathf.Lerp(settings.curlJointDegrees, settings.stretchJointDegrees, snap), 0f, settle);
            targetTail = Mathf.Lerp(Mathf.Lerp(settings.curlTailDegrees, settings.stretchTailDegrees, snap), 0f, settle);
            targetPitch = Mathf.Lerp(Mathf.Lerp(settings.curlPitchDegrees, settings.stretchPitchDegrees, snap),
                                     settings.curlPitchDegrees, settle);
            targetHeight = settings.hopHeight * 4f * p * (1f - p);
            targetAntenna = settings.antennaSwingDegrees * Mathf.Sin(p * Mathf.PI);
        }

        // Durumlar arasý geçiþ sert olmasýn diye hedefe yumuþakça yaklaþ.
        float k = 1f - Mathf.Exp(-sharpness * Time.deltaTime);
        joint = Mathf.Lerp(joint, targetJoint, k);
        tailAngle = Mathf.Lerp(tailAngle, targetTail, k);
        pitch = Mathf.Lerp(pitch, targetPitch, k);
        antenna = Mathf.Lerp(antenna, targetAntenna, k);
        height = targetHeight;   // yükseklik doðrudan uygulanýr; yay bozulmasýn

        float sign = invertBend ? -1f : 1f;
        Quaternion bend = Quaternion.Euler(sign * joint, 0f, 0f);
        for (int i = 0; i < segments.Length; i++) segments[i].localRotation = segmentRest[i] * bend;
        tail.localRotation = tailRest * Quaternion.Euler(sign * tailAngle, 0f, 0f);
        head.localRotation = headRest * Quaternion.Euler(sign * pitch, 0f, 0f);
        model.localPosition = modelRestPosition + Vector3.up * height;

        // Antenler: beklerken hafif salýným, havadayken geriye yatma.
        float sway = Mathf.Sin(Time.time * 3f) * 3f;
        if (antennaLeft != null) antennaLeft.localRotation = antennaLeftRest * Quaternion.Euler(sign * (antenna + sway), 0f, 0f);
        if (antennaRight != null) antennaRight.localRotation = antennaRightRest * Quaternion.Euler(sign * (antenna - sway), 0f, 0f);
    }

    Transform Find(string partName)
    {
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            if (t.name == partName) return t;
        return null;
    }

    static float Ease(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, x));
}