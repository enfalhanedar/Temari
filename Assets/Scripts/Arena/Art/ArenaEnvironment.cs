using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// ArenaEnvironmentProfile'ı RenderSettings'e uygular (editörde ve oyunda). Arena_Art prefab'ının kökünde durur.
/// sun atanmışsa RenderSettings.sun olur (gökyüzü ve flare için).
/// Oyunda: arenanın bake edilmiş ışık verisi (LightingData) yok. Sahne başka bir sahneden yüklenince
/// Unity ortam ışığı probunu ve varsayılan yansımayı siyah bırakır (editör bunları yalnız editörde
/// açık sahne için hesaplar; build'de de hep bu durum olur). Start'ta ikisi gökyüzünden yeniden kurulur.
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

    IEnumerator Start()
    {
        if (!Application.isPlaying) yield break;
        yield return null;   // yüklenen sahnenin RenderSettings'i etkin olsun
        RebuildEnvironmentLighting();
    }

    ReflectionProbe skyProbe;

    /// <summary>Ortam ışığı probunu ve gökyüzü yansımasını mevcut RenderSettings'ten yeniden hesaplar.
    /// Işık değerlerini değiştirmez; editörde doğrudan açılan sahnenin aldığı sonucu üretir.</summary>
    public void RebuildEnvironmentLighting()
    {
        DynamicGI.UpdateEnvironment();
        if (RenderSettings.defaultReflectionMode != DefaultReflectionMode.Skybox) return;
        if (skyProbe == null)
        {
            var go = new GameObject("RuntimeSkyReflection") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            skyProbe = go.AddComponent<ReflectionProbe>();
            skyProbe.mode = ReflectionProbeMode.Realtime;
            skyProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            skyProbe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            skyProbe.clearFlags = ReflectionProbeClearFlags.Skybox;
            skyProbe.cullingMask = 0;   // yalnız gökyüzü, varsayılan yansıma gibi
            skyProbe.resolution = RenderSettings.defaultReflectionResolution;
            skyProbe.size = Vector3.one * 100000f;
            skyProbe.boxProjection = false;
            skyProbe.importance = 0;
            skyProbe.intensity = RenderSettings.reflectionIntensity;
        }
        skyProbe.RenderProbe();
    }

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
