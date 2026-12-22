using System;
using UnityEngine;

/// <summary>
/// SE417 arenası: doğal sınır kompozisyonları (Temari > SE417 > Boundary). Yalnız editör aracı okur.
/// Her girdi bir kit kopyasını arena merkezine göre kutupsal konuma yerleştirir. Kitler sahnedeki mevcut Tripo objeleri
/// (LOD ve collider'larıyla kopyalanır) ya da bambu kümesi prefab'larıdır.
/// </summary>
[CreateAssetMenu(menuName = "Temari/Arena/Boundary Dressing Settings", fileName = "ArenaBoundaryDressing")]
public class ArenaBoundaryDressingSettings : ScriptableObject
{
    [Serializable]
    public class Kit
    {
        public string name;
        [Tooltip("Arena_BlenderEdits altındaki kaynak obje (LOD'ları ve _COL / __U##_COL collider'larıyla kopyalanır).")]
        public string sceneSource;
        [Tooltip("Ya da hazır prefab (bambu kümeleri).")]
        public GameObject prefab;
        [Tooltip("Gömülme payı, görsel yüksekliğin oranı.")]
        [Range(0f, 0.6f)] public float sink = 0.15f;
    }

    [Serializable]
    public class Entry
    {
        public string kit;
        [Tooltip("Derece; 0 = +Z (kuzey), 90 = +X.")]
        public float angle;
        [Tooltip("Arena merkezinden uzaklık (m).")]
        public float radius;
        public float scale = 1f;
        [Tooltip("Merkeze bakan yöne göre ek dönüş (derece).")]
        public float yaw;
        [Tooltip("Not: hangi sektör / neden.")]
        public string note;
    }

    public Kit[] kits = new Kit[0];
    public Entry[] entries = new Entry[0];

    [Header("Eski prosedürel bambu")]
    [Tooltip("Arena_Perimeter/Boundary/Bamboo_* kapatılır (silinmez); her birinin yerine bir bambu kümesi kurulur.")]
    public bool replaceProceduralBamboo = true;
    public string[] bambooKits = { "BambooA", "BambooB", "BambooC" };
    public Vector2 bambooScale = new Vector2(0.9f, 1.15f);

    [Header("Doğrulama")]
    [Tooltip("Top yarıçapları (m): mevcut ve en küçük test çapı.")]
    public float[] probeRadii = { 0.73f, 0.6f };
    [Tooltip("Top merkezinin zeminden ek yüksekliği (m): yuvarlanan ve zıplayan top.")]
    public float[] probeHeights = { 0f, 2f, 4f };
    public float scanFrom = 85f;
    public float scanTo = 120f;
    public float scanAngleStep = 0.25f;
}
