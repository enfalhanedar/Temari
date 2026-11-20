using UnityEngine;

/// <summary>
/// Kaçan karidesin ayarları.
/// Oluşturmak için: Project'te sağ tık > Create > Temari > Shrimp Settings
/// </summary>
[CreateAssetMenu(fileName = "ShrimpSettings", menuName = "Temari/Shrimp Settings")]
public class ShrimpSettings : ScriptableObject
{
    [Header("Kaçış")]
    [Tooltip("Ortalama kaçış hızı (m/s). GDD: 6")]
    public float moveSpeed = 6f;
    [Tooltip("Temari bu mesafeden yakına gelince kaçmaya başlar (m).")]
    public float fleeRadius = 6f;
    [Tooltip("Zemin aramak için aşağı doğru bakılan mesafe (m).")]
    public float groundCheckDepth = 1.5f;
    [Tooltip("Karidesin inebileceği en dik yüzey (derece). Daha dik yokuşlara zıplamaz.")]
    public float maxSlope = 35f;

    [Header("Zıplama")]
    [Tooltip("Zıplamadan önce yerde kıvrılma süresi (s).")]
    public float curlSeconds = 0.10f;
    [Tooltip("Havada kalma süresi (s).")]
    public float hopSeconds = 0.24f;
    [Tooltip("Zıplamanın en yüksek noktası (m).")]
    public float hopHeight = 0.30f;
    [Tooltip("Kaçış yönüne dönme hızı (derece/s).")]
    public float turnDegreesPerSecond = 720f;

    [Header("Zıplama animasyonu (derece; eksi = içe kıvrıl)")]
    [Tooltip("Beklerken burnun aşağı eğimi.")]
    public float idlePitchDegrees = 15f;
    [Tooltip("Kıvrılırken her menteşenin dönüşü.")]
    public float curlJointDegrees = -8f;
    public float curlTailDegrees = -6f;
    public float curlPitchDegrees = 24f;
    [Tooltip("Kıvrılırken gövdenin yere çökmesi (m).")]
    public float curlSink = 0.05f;
    [Tooltip("Sıçrarken her menteşenin açılması.")]
    public float stretchJointDegrees = 15f;
    public float stretchTailDegrees = 24f;
    [Tooltip("Sıçrarken burnun eğimi (eksi = yukarı).")]
    public float stretchPitchDegrees = -22f;
    [Tooltip("Havadayken antenlerin geriye yatması.")]
    public float antennaSwingDegrees = 14f;
}