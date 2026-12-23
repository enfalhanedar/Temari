using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// P9: build sırasında bir sahneden çıkarılacak kapalı eski kökler. Kayıtlı sahne değişmez; yalnız build kopyasından
/// çıkarılır (LegacyBuildStrip). Her kök adla, sahnenin kökünde, kapalı ve beklenen obje sayısıyla doğrulanır;
/// bir koşul tutmazsa hiçbir şey çıkarılmaz ve build eski davranışla sürer.
/// </summary>
[CreateAssetMenu(menuName = "Temari/Build/Legacy Build Strip Settings", fileName = "LegacyBuildStrip")]
public class LegacyBuildStripSettings : ScriptableObject
{
    [System.Serializable]
    public class StripRoot
    {
        [Tooltip("Sahnenin kökündeki objenin tam adı.")]
        public string name;
        [Tooltip("Alt objeler dahil beklenen obje sayısı (0 = denetlenmez). Farklıysa hiçbir şey çıkarılmaz.")]
        public int expectedObjectCount;
        [TextArea] public string note;
    }

    [Tooltip("Kapalıysa build'de hiçbir şey çıkarılmaz.")]
    public bool enabled = true;
    [Tooltip("Sahnenin proje yolu (ör. Assets/Scenes/Level01_Kitchen.unity).")]
    public string scenePath = "Assets/Scenes/Level01_Kitchen.unity";
    public List<StripRoot> roots = new List<StripRoot>();
}
