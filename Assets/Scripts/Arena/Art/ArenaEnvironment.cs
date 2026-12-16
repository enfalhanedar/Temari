using UnityEngine;

/// <summary>
/// ArenaEnvironmentProfile'ı RenderSettings'e uygular (editörde ve oyunda). Arena_Art prefab'ının kökünde durur.
/// sun atanmışsa RenderSettings.sun olur (gökyüzü ve flare için).
/// </summary>
[ExecuteAlways]
public class ArenaEnvironment : MonoBehaviour
{
    public ArenaEnvironmentProfile profile;
    [Tooltip("Ana güneş ışığı (prefab içindeki Directional Light).")]
    public Light sun;

    void OnEnable()
    {
        ArenaEnvironmentProfile.Changed += OnProfileChanged;
        Apply();
    }

    void OnDisable() => ArenaEnvironmentProfile.Changed -= OnProfileChanged;

    void OnValidate() => Apply();

    void OnProfileChanged(ArenaEnvironmentProfile p)
    {
        if (p == profile) Apply();
    }

    public void Apply()
    {
        if (sun != null) RenderSettings.sun = sun;
        ArenaEnvironmentProfile p = profile;
        if (p == null) return;
        if (p.overrideSkybox && p.skybox != null) RenderSettings.skybox = p.skybox;
        if (p.overrideAmbient)
        {
            RenderSettings.ambientMode = p.ambientMode;
            RenderSettings.ambientSkyColor = p.skyColor;
            RenderSettings.ambientEquatorColor = p.equatorColor;
            RenderSettings.ambientGroundColor = p.groundColor;
            RenderSettings.ambientLight = p.skyColor;
            RenderSettings.ambientIntensity = p.ambientIntensity;
        }
        if (p.overrideFog)
        {
            RenderSettings.fog = p.fog;
            RenderSettings.fogMode = p.fogMode;
            RenderSettings.fogColor = p.fogColor;
            RenderSettings.fogDensity = p.fogDensity;
            RenderSettings.fogStartDistance = p.fogStart;
            RenderSettings.fogEndDistance = p.fogEnd;
        }
        if (p.overrideReflections) RenderSettings.reflectionIntensity = p.reflectionIntensity;
    }
}
