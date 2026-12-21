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
}
