using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Arena ortam ayarları (gökyüzü, ortam ışığı, sis, yansıma) bir asset'te: Assets/Art/Arena/ArtKit/Lighting/.
/// Sahibi sanat tarafıdır. Sahnedeki Arena_Art prefab'ındaki ArenaEnvironment uygular; böylece bu ayarlar için
/// sahne dosyasını değiştirmek gerekmez. Her grup yalnız "override" açıksa uygulanır (kapalıyken sahnedeki değer kalır).
/// </summary>
[CreateAssetMenu(fileName = "ArenaEnvironment", menuName = "Temari/SE417/Art/Environment Profile")]
public class ArenaEnvironmentProfile : ScriptableObject
{
    public static event Action<ArenaEnvironmentProfile> Changed;

    [Header("Gökyüzü")]
    public bool overrideSkybox;
    public Material skybox;

    [Header("Ortam ışığı")]
    public bool overrideAmbient;
    public AmbientMode ambientMode = AmbientMode.Skybox;
    [ColorUsage(false, true)] public Color skyColor = new Color(0.55f, 0.6f, 0.7f);
    [ColorUsage(false, true)] public Color equatorColor = new Color(0.45f, 0.42f, 0.4f);
    [ColorUsage(false, true)] public Color groundColor = new Color(0.25f, 0.22f, 0.2f);
    [Min(0f)] public float ambientIntensity = 1f;

    [Header("Sis")]
    public bool overrideFog;
    public bool fog;
    public FogMode fogMode = FogMode.Linear;
    public Color fogColor = new Color(0.8f, 0.75f, 0.75f);
    [Min(0f)] public float fogDensity = 0.004f;
    public float fogStart = 60f;
    public float fogEnd = 260f;

    [Header("Yansıma")]
    public bool overrideReflections;
    [Range(0f, 1f)] public float reflectionIntensity = 1f;

    void OnValidate() => Changed?.Invoke(this);
}
