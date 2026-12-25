using UnityEngine;

/// <summary>
/// Arena bitki örtüsünün uzak LOD seviyelerinde gölge düşürmeyi kapatma kuralları (performans; yakın gölgeler aynı kalır).
/// Bir LOD seviyesi, lodBias 1'de en az minLodStartDistance metrede başlıyorsa "uzak" sayılır; daha yüksek lodBias
/// (High ve üstü) seviyeyi daha da uzağa iter. LOD0'da da kullanılan renderer'lara dokunulmaz.
/// Uygulayan araç: Temari > SE417 > Rendering > Apply / Validate Distant Foliage Shadows. Yalnız arena sahnesini değiştirir.
/// </summary>
public class ArenaFoliageShadowSettings : ScriptableObject
{
    [Tooltip("LODGroup adı bunlardan biriyle başlıyorsa bitki sayılır.")]
    public string[] namePrefixes = { "VEG", "P3_", "SakuraFar" };
    [Tooltip("LODGroup adı bunlardan birini içeriyorsa bitki sayılır (ör. sınır bambu ve sakuraları).")]
    public string[] nameKeywords = { "Bamboo", "Sakura", "Weeping", "Pine", "Bonsai", "Bush", "Shrub", "Azalea", "Maple" };
    [Tooltip("Bu shader'ı kullanan bir renderer içeren LODGroup da bitki sayılır.")]
    public string[] foliageShaders = { "Temari/Foliage" };
    [Tooltip("Adı bunlarla başlayan LODGroup'lar hiç değiştirilmez (geçiş platformları, mimari, süsler).")]
    public string[] excludedPrefixes = { "TRV", "ARC", "DEC", "MOD" };

    [Tooltip("Bu seviye lodBias 1'de bu mesafeden (m) önce başlıyorsa yakın sayılır ve gölgesi korunur.")]
    [Min(0f)] public float minLodStartDistance = 40f;
    [Tooltip("Mesafe hesabında kullanılan dikey görüş açısı (oyun kamerası).")]
    [Range(20f, 120f)] public float referenceFov = 60f;
}
