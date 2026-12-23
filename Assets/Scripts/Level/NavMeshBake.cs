using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bir sahnenin çevrimdışı hazırlanmış (bake) yol ağı. İçindeki NavMeshData, oyunun çalışma anında kendi kurduğu ağın
/// birebir kopyasıdır (aynı kaynaklar, aynı ajan ölçüsü, aynı ayarlar); oyun onu baştan üretmek yerine doğrudan yükler.
/// - Yalnız bir editör aracı yazar (SE417: Temari > SE417 > Navigation > Rebake Arena NavMesh). Elle düzenlenmez.
/// - Parmak izi (fingerprint) sahnenin yürünebilir geometrisini özetler. Yüklemede yeniden hesaplanır; uyuşmazsa
///   (collider, mesh, terrain, etkinlik, ajan ölçüsü ya da Unity sürümü değiştiyse) bake kullanılmaz ve
///   LevelNavMesh eskisi gibi çalışma anında üretir.
/// - Atanmadığında (Level01, Level02) hiçbir şey değişmez.
/// </summary>
public class NavMeshBake : ScriptableObject
{
    [Tooltip("Bake'teki yol ağı (bu asset'in alt nesnesi).")]
    public NavMeshData data;

    [Header("Doğrulama (araç yazar)")]
    public string sceneName;
    public string unityVersion;
    [Tooltip("Tüm parmak izi (hex).")]
    public string fingerprint;
    [Tooltip("Bölüm parmak izleri; eski bake'in neden reddedildiğini raporlamak için.")]
    public string collidersHash, terrainHash, zonesHash, settingsHash;
    public int sourceCount;

    [Header("Ajan ölçüsü (bake anında)")]
    public float agentRadius;
    public float agentHeight;
    public float agentMaxSlope;
    public float agentStepHeight;
    public bool includeTerrain;

    [Header("Bilgi")]
    public string bakedAt;
    public int triangles;
    [Tooltip("Sıralı, nicelenmiş üçgenlerin karması: üçgen sırasından bağımsız geometri eşitliği testi.")]
    public string geometryHash;
    [Tooltip("Bake'i çalışma anı ağından üreten bağlam (doğrudan açılış / menü, zorluk).")]
    public string bakeContext;
}
