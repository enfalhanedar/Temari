using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// P2: player build'inde static batching yapılacak sahne kökleri. Kayıtlı sahne değişmez; birleştirme yalnız build kopyasında
/// yapılır (StaticBatchBuildStep). Her girdi sahne yolu, kök adı ve beklenen aday sayısıyla doğrulanır; bir koşul
/// tutmazsa o sahnede hiçbir şey birleştirilmez ve build eski davranışla sürer.
/// </summary>
[CreateAssetMenu(menuName = "Temari/Build/Static Batch Build Settings", fileName = "StaticBatchBuild")]
public class StaticBatchBuildSettings : ScriptableObject
{
    [System.Serializable]
    public class SceneRoot
    {
        [Tooltip("Sahnenin proje yolu (ör. Assets/Scenes/MainMenu.unity).")]
        public string scenePath;
        [Tooltip("Sahnenin kökündeki, statik geometriyi taşıyan objenin tam adı.")]
        public string rootName;
        [Tooltip("Dışlama kurallarından geçen renderer sayısı. Farklıysa o sahnede hiçbir şey birleştirilmez.")]
        public int expectedRendererCount;
        [TextArea] public string note;
    }

    [Tooltip("Kapalıysa build'de hiçbir şey birleştirilmez.")]
    public bool enabled = true;
    public List<SceneRoot> scenes = new List<SceneRoot>();

    [Header("Dışlama kuralları")]
    [Tooltip("Bu shader adlarıyla başlayan materyaller dışlanır (köşe animasyonu, rüzgâr, sıvı; nesne uzayına bağlı).")]
    public List<string> excludedShaderPrefixes = new List<string> { "Temari/" };
    [Tooltip("Bu adı taşıyan objeler ve altları dışlanır (çalışma anında mesh'i okunan ya da adla bulunan objeler).")]
    public List<string> excludedObjectNames = new List<string> { "GP_SoySauceBowl", "ToppingAnchor" };
    [Tooltip("Hareket etmeyen, yalnız veri taşıyan proje bileşenleri; bunlar objeyi dışlamaz.")]
    public List<string> passiveComponents = new List<string> { "LevelBuildLedger", "BlenderUserProperties" };
}
