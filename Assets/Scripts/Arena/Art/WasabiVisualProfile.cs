using UnityEngine;

/// <summary>
/// Bir Challenge wasabi varyantının görünümü (Assets/Art/Arena/ArtKit/Wasabi). Sahibi sanat tarafıdır.
/// Oynanış tanımı (WasabiVariant, WasabiSettings) ayrı ve seviye sahibinindir; bu asset yalnız görünümü taşır.
/// Hangi varyantın hangi profili kullanacağı Arena_Art prefab'ındaki ArenaWasabiVisuals listesindedir.
/// Yalnız wasabi'nin "Visual" alt objesi değişir: collider, Rigidbody, yapay zekâ ve animasyon aynı kalır.
/// Boş bir profil (model ve materyal yok) varsayılan görünümü bırakır.
/// </summary>
[CreateAssetMenu(fileName = "WasabiVisual", menuName = "Temari/SE417/Art/Wasabi Visual Profile")]
public class WasabiVisualProfile : ScriptableObject
{
    [Tooltip("İsteğe bağlı: varsayılan model yerine gösterilecek model (yalnız görsel; collider ve script'leri kaldırılır). " +
             "Visual alt objesinin altına konur, wasabi'nin zıplama ve eğilme animasyonu ona da uygulanır.")]
    public GameObject modelPrefab;
    [Tooltip("Model değiştirildiğinde ölçek çarpanı.")]
    [Min(0.01f)] public float modelScale = 1f;
    [Tooltip("İsteğe bağlı: varsayılan modelin materyal slotları (sırayla). Boş slot orijinal materyali korur.")]
    public Material[] materialOverrides = new Material[0];

    /// <summary>Spawn sırasında, wasabi aktifleşmeden önce çağrılır.</summary>
    public void ApplyTo(GameObject wasabi)
    {
        Transform visual = wasabi.transform.Find("Visual");
        if (visual == null) { Debug.LogWarning($"WasabiVisualProfile {name}: 'Visual' child not found.", wasabi); return; }

        Renderer[] original = visual.GetComponentsInChildren<Renderer>(true);
        if (materialOverrides != null && materialOverrides.Length > 0)
            foreach (Renderer r in original)
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length && i < materialOverrides.Length; i++)
                    if (materialOverrides[i] != null) mats[i] = materialOverrides[i];
                r.sharedMaterials = mats;
            }

        if (modelPrefab == null) return;
        foreach (Renderer r in original) r.enabled = false;
        GameObject model = Instantiate(modelPrefab, visual, false);
        model.name = modelPrefab.name;
        model.transform.localScale *= modelScale;
        // Model yalnız görseldir: oynanışa karışabilecek bileşenler, wasabi aktifleşmeden hemen kaldırılır.
        foreach (MonoBehaviour mb in model.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(mb);
        foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(rb);
        foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) DestroyImmediate(c);
    }
}
