using UnityEngine;

/// <summary>
/// Kaçan karidesin ayarlarý.
/// Oluþturmak için: Project'te sað týk > Create > Temari > Shrimp Settings
/// </summary>
[CreateAssetMenu(fileName = "ShrimpSettings", menuName = "Temari/Shrimp Settings")]
public class ShrimpSettings : ScriptableObject
{
    [Header("Kaçýþ")]
    [Tooltip("Ortalama kaçýþ hýzý (m/s). GDD: 6")]
    public float moveSpeed = 6f;
    [Tooltip("Temari bu mesafeden yakýna gelince kaçmaya baþlar (m).")]
    public float fleeRadius = 6f;
    [Tooltip("Zemin aramak için aþaðý doðru bakýlan mesafe (m).")]
    public float groundCheckDepth = 1.5f;

    [Header("Zýplama")]
    [Tooltip("Zýplamadan önce yerde kývrýlma süresi (s).")]
    public float curlSeconds = 0.10f;
    [Tooltip("Havada kalma süresi (s).")]
    public float hopSeconds = 0.24f;
    [Tooltip("Zýplamanýn en yüksek noktasý (m).")]
    public float hopHeight = 0.30f;
    [Tooltip("Kaçýþ yönüne dönme hýzý (derece/s).")]
    public float turnDegreesPerSecond = 720f;

    [Header("Zýplama animasyonu (derece; eksi = içe kývrýl)")]
    [Tooltip("Beklerken burnun aþaðý eðimi.")]
    public float idlePitchDegrees = 15f;
    [Tooltip("Kývrýlýrken her menteþenin dönüþü.")]
    public float curlJointDegrees = -8f;
    public float curlTailDegrees = -6f;
    public float curlPitchDegrees = 24f;
    [Tooltip("Kývrýlýrken gövdenin yere çökmesi (m).")]
    public float curlSink = 0.05f;
    [Tooltip("Sýçrarken her menteþenin açýlmasý.")]
    public float stretchJointDegrees = 15f;
    public float stretchTailDegrees = 24f;
    [Tooltip("Sýçrarken burnun eðimi (eksi = yukarý).")]
    public float stretchPitchDegrees = -22f;
    [Tooltip("Havadayken antenlerin geriye yatmasý.")]
    public float antennaSwingDegrees = 14f;
}