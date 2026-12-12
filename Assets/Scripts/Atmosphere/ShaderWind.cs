using UnityEngine;

/// <summary>
/// WindZone'daki (WindGusts) rüzgârı shader'lara aktarır: Temari/Foliage, Temari/Cloth ve Temari/Liquid
/// _TemariWind (yön * güç, w = esinti) ve _TemariWindTime değerlerini okur.
/// Zaman Time.deltaTime ile ilerler: oyun duraklayınca bitkiler, perdeler ve dalgacıklar da durur.
/// WindGusts ile aynı objeye eklenir (Temari > Setup Leaves ve Temari > Kitchen > Build Level ekler).
/// </summary>
[RequireComponent(typeof(WindZone))]
public class ShaderWind : MonoBehaviour
{
    static readonly int WindId = Shader.PropertyToID("_TemariWind");
    static readonly int TimeId = Shader.PropertyToID("_TemariWindTime");

    [SerializeField] AmbienceSettings settings;

    WindZone zone;
    float time;

    void Awake() => zone = GetComponent<WindZone>();

    void Update()
    {
        float scale = settings != null ? settings.shaderWindScale : 1f;
        float gustInfluence = settings != null ? settings.gustInfluence : 0.7f;
        time += Time.deltaTime;
        Vector3 dir = transform.forward;
        dir.y = 0f;
        dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.right;
        float strength = zone.windMain * scale;
        float gust = Mathf.Clamp01(zone.windTurbulence * gustInfluence);
        Shader.SetGlobalVector(WindId, new Vector4(dir.x * strength, 0f, dir.z * strength, gust));
        Shader.SetGlobalFloat(TimeId, time + 0.001f);
    }

    void OnDisable()
    {
        Shader.SetGlobalVector(WindId, Vector4.zero);
        Shader.SetGlobalFloat(TimeId, 0f);
    }
}
