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

        // Fiziksel ölçek: prefab'ın kendi ölçeğine göre (birikmez). Kök ölçeklenince collider, görsel model ve
        // animatörün yerel zıplama/uzama değerleri birlikte büyür; motor ve rota bulucu yarıçapı collider'dan okur.
        float scale = preset != null ? Mathf.Max(0.1f, preset.wasabiScale) : 1f;
        w.transform.localScale = prefab.transform.localScale * scale;
        w.transform.position = GroundedPosition(w);

        if (variant != null && variant.settings != null)
        {
            WasabiSettings s = Instantiate(variant.settings);
            s.name = variant.settings.name + " (runtime)";
            s.navIncludeTerrain = true;                      // açık arena: terrain de yürünebilir yüzeydir
            if (preset != null)
            {
                s.chaseSpeed *= preset.wasabiSpeed;
                s.wanderSpeed *= preset.wasabiSpeed;
                s.detectRadius *= preset.wasabiSight;
                s.loseRadius *= preset.wasabiSight;
                s.forgetSeconds *= preset.wasabiPersistence;
                s.noticeSeconds *= preset.wasabiNoticeDelay;
                // Boyutla gelen ölçüler (dünya birimi): göz yüksekliği ve yol ağında geçebileceği en alçak tavan.
                s.eyeHeight *= scale;
                s.navAgentHeight *= scale;
            }
            foreach (WasabiBrain c in w.GetComponentsInChildren<WasabiBrain>(true)) c.Configure(s);
            foreach (WasabiMotor c in w.GetComponentsInChildren<WasabiMotor>(true)) c.Configure(s);
            foreach (WasabiNavigator c in w.GetComponentsInChildren<WasabiNavigator>(true)) c.Configure(s);
            foreach (WasabiAnimator c in w.GetComponentsInChildren<WasabiAnimator>(true)) c.Configure(s);
        }

        // Temas: hasar her zaman 1 kalp; savrulma ve yavaşlama süresi zorluğa göre (paylaşılan HazardSettings'in kopyası).
        if (preset != null && (preset.wasabiKnockback != 1f || preset.wasabiSlowDuration != 1f))
        {
            foreach (WasabiHazard h in w.GetComponentsInChildren<WasabiHazard>(true))
            {
                if (h.Settings == null) continue;
                HazardSettings hs = Instantiate(h.Settings);
                hs.name = h.Settings.name + " (runtime)";
                hs.wasabiKnockback *= preset.wasabiKnockback;
                hs.wasabiKnockbackUp *= preset.wasabiKnockback;
                hs.wasabiSlowSeconds *= preset.wasabiSlowDuration;
                h.Configure(hs);
            }
        }

        w.transform.SetParent(transform, true);
        Destroy(holder);
        Spawned = w;
        return w;
    }

    /// <summary>
    /// Kürenin tabanı noktanın altındaki zemine otursun (büyütülmüş wasabi zemine gömülüp fırlamasın).
    /// Zemin bulunamazsa nokta olduğu gibi kalır. Temari, trigger'lar ve hareketli gövdeler zemin sayılmaz.
    /// </summary>
    Vector3 GroundedPosition(GameObject w)
    {
        Vector3 p = transform.position;
        SphereCollider sphere = w.GetComponent<SphereCollider>();
        if (sphere == null) return p;
        Vector3 s = w.transform.lossyScale;
        float r = sphere.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        float centerOffset = sphere.center.y * Mathf.Abs(s.y);
        RaycastHit[] hits = Physics.RaycastAll(p + Vector3.up * 2f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.attachedRigidbody != null || hit.collider.transform.IsChildOf(w.transform)) continue;
            if (hit.point.y > p.y + 1f) continue;            // noktanın üstündeki dal/çatı zemin değildir
            if (hit.point.y > best) best = hit.point.y;
        }
        if (float.IsNegativeInfinity(best)) return p;
        p.y = best + r - centerOffset + 0.02f;
        return p;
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
