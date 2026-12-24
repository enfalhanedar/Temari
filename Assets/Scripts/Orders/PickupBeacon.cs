using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Toplanabilir malzemeyi uzaktan fark edilir yapar:
/// - Modeli ve toplama alanını büyütür (PickupSettings.modelScale).
/// - Altındaki zemine nabız gibi atan bir halka ve küçük bir nokta ışık koyar.
/// İşaret malzemeyle birlikte hareket eder (kaçan karides dahil), malzemenin dönmesinden ve
/// süzülmesinden etkilenmez; malzeme toplanıp kapanınca kendiliğinden kaybolur.
/// Görsel parçalar çalışma anında üretilir; prefab'a yalnızca bu bileşen, ayar ve materyal eklenir
/// (Temari > Setup Pickup Beacons).
/// </summary>
[RequireComponent(typeof(IngredientPickup))]
public class PickupBeacon : MonoBehaviour
{
    [SerializeField] PickupSettings settings;
    [Tooltip("Saydam, köşe rengini kullanan materyal (Temari > Setup Pickup Beacons oluşturur).")]
    [SerializeField] Material glowMaterial;
    [Tooltip("Kapalıysa model büyütülmez (boyutu başka bir yerde ayarlanan pickup'lar için, ör. karides).")]
    [SerializeField] bool scaleModel = true;
    [Tooltip("Kapalıysa zemindeki nabız halkası kurulmaz; ışık ve model ölçeği aynı kalır (ör. SE417 R1 pickup'ları).")]
    [SerializeField] bool showGroundRing = true;
    [Tooltip("Kapalıysa zemini aydınlatan nokta ışık kurulmaz (ör. SE417 R1 pickup'ları).")]
    [SerializeField] bool showLight = true;

    const int Segments = 24;

    Transform beacon;
    Transform ring;
    Light glowLight;
    Mesh ringMesh;
    float phase;

    void Awake()
    {
        if (settings == null || glowMaterial == null)
        {
            Debug.LogWarning("PickupBeacon: Settings ya da Glow Material boş; işaret kapalı.", this);
            enabled = false;
            return;
        }

        if (scaleModel) transform.localScale *= settings.modelScale;

        Ingredient ingredient = GetComponent<IngredientPickup>().Ingredient;
        Color color = ingredient != null ? ingredient.color : Color.white;
        phase = Random.Range(0f, Mathf.PI * 2f);                  // işaretler aynı anda atmasın

        beacon = new GameObject("Beacon").transform;
        beacon.SetParent(transform, false);

        if (showGroundRing)
        {
            ringMesh = BuildRing(color);
            ring = CreatePart("Ring", ringMesh, beacon);
        }

        if (showLight)
        {
            var lightObject = new GameObject("Glow");
            lightObject.transform.SetParent(transform, false);
            glowLight = lightObject.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = color;
            glowLight.range = settings.lightRange;
            glowLight.intensity = settings.lightIntensity;
            glowLight.shadows = LightShadows.None;
        }
    }

    void LateUpdate()
    {
        // İşaret dünyada dik durur ve zemine oturur; malzemenin dönüşü, süzülmesi ve ölçeği ona geçmez.
        Vector3 p = transform.position;
        float groundY = p.y - 0.5f;
        if (Physics.Raycast(p, Vector3.down, out RaycastHit hit, settings.groundProbeDistance, ~0, QueryTriggerInteraction.Ignore))
            groundY = hit.point.y;
        beacon.SetPositionAndRotation(new Vector3(p.x, groundY + 0.03f, p.z), Quaternion.identity);
        float parentScale = transform.lossyScale.x;
        beacon.localScale = Vector3.one / Mathf.Max(0.0001f, parentScale);

        float pulse = Mathf.Sin(Time.time * settings.pulseSpeed * Mathf.PI * 2f + phase);
        if (ring != null) ring.localScale = Vector3.one * (1f + settings.pulseAmount * pulse);
        if (glowLight != null) glowLight.intensity = settings.lightIntensity * (0.85f + 0.15f * pulse);
    }

    void OnDestroy()
    {
        if (ringMesh != null) Destroy(ringMesh);
    }

    Transform CreatePart(string partName, Mesh mesh, Transform parent)
    {
        var go = new GameObject(partName);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = glowMaterial;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return go.transform;
    }

    /// <summary>Yumuşak kenarlı halka: iç ve dış kenar saydam, ortası ringAlpha.</summary>
    Mesh BuildRing(Color color)
    {
        float[] radii = { settings.ringRadius - settings.ringWidth, settings.ringRadius, settings.ringRadius + settings.ringWidth * 0.5f };
        float[] alphas = { 0f, settings.ringAlpha, 0f };
        int rows = radii.Length;
        var vertices = new Vector3[(Segments + 1) * rows];
        var colors = new Color[vertices.Length];
        var triangles = new int[Segments * (rows - 1) * 6];
        for (int i = 0; i <= Segments; i++)
        {
            float a = i / (float)Segments * Mathf.PI * 2f;
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            for (int r = 0; r < rows; r++)
            {
                vertices[i * rows + r] = d * Mathf.Max(0f, radii[r]);
                Color c = color; c.a = alphas[r];
                colors[i * rows + r] = c;
            }
        }
        int k = 0;
        for (int i = 0; i < Segments; i++)
            for (int r = 0; r < rows - 1; r++)
            {
                int a0 = i * rows + r, a1 = a0 + 1, b0 = a0 + rows, b1 = b0 + 1;
                triangles[k++] = a0; triangles[k++] = b0; triangles[k++] = a1;   // üstten bakınca saat yönü
                triangles[k++] = b0; triangles[k++] = b1; triangles[k++] = a1;
            }
        return Finish("PickupRing", vertices, colors, triangles);
    }

    static Mesh Finish(string meshName, Vector3[] vertices, Color[] colors, int[] triangles)
    {
        var mesh = new Mesh { name = meshName, vertices = vertices, colors = colors, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
