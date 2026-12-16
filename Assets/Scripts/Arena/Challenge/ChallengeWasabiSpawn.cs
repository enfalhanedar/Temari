using UnityEngine;

/// <summary>
/// Challenge arenasında bir wasabi doğma noktası. ChallengeManager oyun başında, seçili zorluğa göre çağırır.
/// Prefab, ayarları atanmadan Awake çalışmasın diye kapalı bir tutucunun altında üretilir, sonra açılır.
/// Paylaşılan wasabi asset'leri değişmez; zorluk çarpanları bir kopyaya uygulanır.
/// </summary>
public class ChallengeWasabiSpawn : MonoBehaviour
{
    [SerializeField] GameObject wasabiPrefab;
    [SerializeField] WasabiVariant variant;
    [Tooltip("Bu zorluk ve üstünde doğar.")]
    [SerializeField] ChallengeDifficulty minDifficulty = ChallengeDifficulty.Easy;
    [Tooltip("Spawn sırası: düşük olan önce doğar (preset'in maxWasabi sınırı için).")]
    [SerializeField] int priority;

    public ChallengeDifficulty MinDifficulty => minDifficulty;
    public int Priority => priority;
    public WasabiVariant Variant => variant;
    public GameObject Spawned { get; private set; }

    /// <summary>Editör kurulum aracı için.</summary>
    public void Setup(GameObject prefab, WasabiVariant v, ChallengeDifficulty min, int order)
    {
        wasabiPrefab = prefab; variant = v; minDifficulty = min; priority = order;
    }

    public GameObject Spawn(ChallengeDifficultyPreset preset)
    {
        GameObject prefab = wasabiPrefab;
        if (prefab == null) { Debug.LogWarning("ChallengeWasabiSpawn: prefab boş.", this); return null; }

        var holder = new GameObject("__WasabiSpawnHolder");
        holder.SetActive(false);
        GameObject w = Instantiate(prefab, transform.position, transform.rotation, holder.transform);
        // Görünüm sanat tarafının profilinden (Arena_Art → ArenaWasabiVisuals); yoksa prefab'ın varsayılanı.
        WasabiVisualProfile look = ArenaWasabiVisuals.Find(variant);
        if (look != null) look.ApplyTo(w);
        w.name = "Wasabi_" + (variant != null ? variant.displayName : "Default") + "_" + name;

        if (variant != null && variant.settings != null)
        {
            WasabiSettings s = Instantiate(variant.settings);
            s.name = variant.settings.name + " (runtime)";
            if (preset != null)
            {
                s.chaseSpeed *= preset.wasabiSpeed;
                s.wanderSpeed *= preset.wasabiSpeed;
                s.detectRadius *= preset.wasabiSight;
                s.loseRadius *= preset.wasabiSight;
                s.forgetSeconds *= preset.wasabiPersistence;
            }
            foreach (WasabiBrain c in w.GetComponentsInChildren<WasabiBrain>(true)) c.Configure(s);
            foreach (WasabiMotor c in w.GetComponentsInChildren<WasabiMotor>(true)) c.Configure(s);
            foreach (WasabiNavigator c in w.GetComponentsInChildren<WasabiNavigator>(true)) c.Configure(s);
            foreach (WasabiAnimator c in w.GetComponentsInChildren<WasabiAnimator>(true)) c.Configure(s);
        }

        w.transform.SetParent(transform, true);
        Destroy(holder);
        Spawned = w;
        return w;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.45f, 0.75f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.7f, 0.7f);
        if (variant != null && variant.settings != null && variant.settings.roamRadius > 0f)
        {
            Gizmos.color = new Color(0.45f, 0.75f, 0.2f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, variant.settings.roamRadius);
        }
    }
}
