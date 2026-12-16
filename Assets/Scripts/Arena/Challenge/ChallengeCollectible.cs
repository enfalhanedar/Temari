using System;
using UnityEngine;

/// <summary>
/// Sahnedeki bir Challenge toplanabiliri. Değer ve görünüm CollectibleDefinition'dan gelir; bu bileşen yalnız
/// yerleşimi (bölge, hangi zorluklarda görüneceği) tutar. Temari dokununca Collected olayı yayınlanır ve obje kapanır.
/// Görsel çalışma anında üretilir; sahnede yalnız boş bir obje ve bu bileşen durur.
/// </summary>
public class ChallengeCollectible : MonoBehaviour
{
    [SerializeField] CollectibleDefinition definition;
    [Tooltip("Bölge adı (sonuç ekranı ve düzen için; ör. Castle, Mountain, Village, River, FarBank, Cave).")]
    [SerializeField] string region = "";
    [Tooltip("Bu zorluk ve üstünde görünür.")]
    [SerializeField] ChallengeDifficulty minDifficulty = ChallengeDifficulty.Easy;
    [Tooltip("Bu zorluk ve altında görünür.")]
    [SerializeField] ChallengeDifficulty maxDifficulty = ChallengeDifficulty.Impossible;

    /// <summary>Herhangi bir toplanabilir toplandığında.</summary>
    public static event Action<ChallengeCollectible> Collected;

    public CollectibleDefinition Definition => definition;
    public string Region => region;

    Transform visual;
    Vector3 basePosition;
    float phase;

    public bool AvailableOn(ChallengeDifficulty d) => d >= minDifficulty && d <= maxDifficulty;

    /// <summary>Editör kurulum aracı için.</summary>
    public void Setup(CollectibleDefinition def, string regionName, ChallengeDifficulty min, ChallengeDifficulty max)
    {
        definition = def; region = regionName; minDifficulty = min; maxDifficulty = max;
    }

    void Awake()
    {
        if (definition == null) { Debug.LogWarning("ChallengeCollectible: Definition boş.", this); enabled = false; return; }
        var trigger = gameObject.GetComponent<SphereCollider>();
        if (trigger == null) trigger = gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = Mathf.Max(0.5f, definition.size * 0.75f);
        BuildVisual();
        basePosition = visual.localPosition;
        phase = UnityEngine.Random.value * 6.28f;
    }

    void BuildVisual()
    {
        if (definition.modelPrefab != null)
        {
            visual = Instantiate(definition.modelPrefab, transform).transform;
            visual.localPosition = Vector3.zero;
            foreach (Collider c in visual.GetComponentsInChildren<Collider>()) Destroy(c);
        }
        else
        {
            PrimitiveType type = definition.placeholderShape == CollectibleDefinition.PlaceholderShape.Cube ? PrimitiveType.Cube
                : definition.placeholderShape == CollectibleDefinition.PlaceholderShape.Capsule ? PrimitiveType.Capsule
                : definition.placeholderShape == CollectibleDefinition.PlaceholderShape.Disc ? PrimitiveType.Cylinder
                : PrimitiveType.Sphere;
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.name = "Visual";
            visual = go.transform;
            visual.SetParent(transform, false);
            float s = definition.size;
            visual.localScale = definition.placeholderShape == CollectibleDefinition.PlaceholderShape.Disc
                ? new Vector3(s, s * 0.08f, s)
                : definition.placeholderShape == CollectibleDefinition.PlaceholderShape.Capsule ? new Vector3(s * 0.6f, s * 0.5f, s * 0.6f)
                : Vector3.one * s;
            if (definition.placeholderShape == CollectibleDefinition.PlaceholderShape.Disc) visual.localRotation = Quaternion.Euler(70f, 0f, 0f);
            Renderer r = go.GetComponent<Renderer>();
            r.material.color = definition.color;
            if (definition.rarity >= CollectibleRarity.Rare)
            {
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", definition.color * 0.6f);
            }
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if (definition.glow)
        {
            var light = new GameObject("Glow").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.type = LightType.Point;
            light.color = definition.color;
            light.range = definition.glowRange;
            light.intensity = definition.glowIntensity;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForceVertex;
        }
    }

    void Update()
    {
        if (visual == null) return;
        visual.Rotate(0f, definition.spinSpeed * Time.deltaTime, 0f, Space.World);
        visual.localPosition = basePosition + Vector3.up * (Mathf.Sin(Time.time * definition.bobSpeed + phase) * definition.bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!enabled || other.GetComponentInParent<TemariController>() == null) return;
        GameManager game = GameManager.Instance;
        if (game != null && game.State != GameState.Playing) return;
        Collected?.Invoke(this);
        gameObject.SetActive(false);
    }
}
