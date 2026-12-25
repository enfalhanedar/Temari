using UnityEngine;

/// <summary>
/// Challenge sonuç kartının yanındaki "posta pulu" fotoğrafı (Assets/Settings/Arena/ResultPhoto.asset). ResultPhotoStamp okur.
/// ChallengeSettings.resultPhoto boşsa fotoğraf yoktur. Ölçüler 1920×1080 arayüz birimidir.
/// </summary>
[CreateAssetMenu(fileName = "ResultPhoto", menuName = "Temari/SE417/Result Photo")]
public class ResultPhotoSettings : ScriptableObject
{
    [Header("Görseller")]
    public Sprite stampPaper;
    [Tooltip("Posta damgası (beyaz; renkle boyanır).")]
    public Sprite postmark;

    [Header("Fotoğraf (oyun kamerasıyla bir kare)")]
    public Vector2Int resolution = new Vector2Int(568, 632);
    [Range(15f, 70f)] public float fieldOfView = 34f;
    [Tooltip("Kameranın Temari'ye uzaklığı (m); arada engel varsa kısalır.")]
    [Min(1f)] public float distance = 5.4f;
    [Tooltip("Bakış yüksekliği sınırları (derece). Yön, sonuç anındaki oyun kamerasından alınır.")]
    public Vector2 elevation = new Vector2(14f, 32f);
    [Tooltip("Bakılan noktanın Temari merkezinden yüksekliği (m).")]
    public float lookOffset = 0.15f;

    [Header("Pul")]
    public Vector2 stampSize = new Vector2(330f, 400f);
    [Tooltip("Pul merkezinin sonuç kartının merkezine göre yeri.")]
    public Vector2 stampPosition = new Vector2(-432f, 40f);
    public float stampAngle = 7f;
    [Tooltip("Fotoğrafın pul kenarlarından iç boşluğu: sol, üst, sağ, alt.")]
    public Vector4 photoInset = new Vector4(23f, 23f, 23f, 61f);
    public Vector2 postmarkSize = new Vector2(220f, 110f);
    [Tooltip("Damga merkezinin pul merkezine göre yeri; çizgiler kartın kâğıdına taşar.")]
    public Vector2 postmarkPosition = new Vector2(150f, 150f);
    public float postmarkAngle = -14f;
    [Range(0f, 1f)] public float postmarkAlpha = 0.72f;

    [Header("Zamanlama (s)")]
    [Min(0f)] public float delay = 0.45f;
    [Min(0.01f)] public float stampSeconds = 0.36f;
    [Min(0f)] public float postmarkDelay = 0.25f;
    [Min(0.01f)] public float postmarkSeconds = 0.18f;
}
