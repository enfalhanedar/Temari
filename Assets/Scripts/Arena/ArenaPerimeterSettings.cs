using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// SE417 arenasının oynanmayan çevresi: dış zemin, katmanlı uzak dağlar, sakura ormanları, köy siluetleri ve oynanabilir
/// alanı çevreleyen doğal sınır (kaya kümeleri, budanmış çalılar, bambu ve ara ara bahçe duvarları).
/// Temari > SE417 > Build Arena Perimeter kullanır; yalnız Arena_Perimeter grubunu yeniden kurar, terrain'e ve rotalara dokunmaz.
/// Uzaklıklar arena merkezinden metredir.
/// </summary>
[CreateAssetMenu(menuName = "Temari/SE417/Arena Perimeter", fileName = "ArenaPerimeter")]
public class ArenaPerimeterSettings : ScriptableObject
{
    [System.Serializable]
    public class MountainLayer
    {
        public float radiusMin = 330f, radiusMax = 430f;
        public float heightMin = 35f, heightMax = 75f;
        [Min(1)] public int count = 16;
        public Color color = Color.gray;
        [Tooltip("0..1: ışıktan bağımsız renk payı (uzaklık pusu). Uzak katmanlar daha düz, daha açık görünür.")]
        [Range(0f, 1f)] public float haze = 0.3f;
    }

    [System.Serializable]
    public class Village
    {
        [Tooltip("Açı (derece): +x = 0, +z'ye doğru artar.")]
        public float angle;
        public float radius = 230f;
        [Min(1)] public int houses = 10;
        public bool pagoda;
    }

    [Tooltip("Rastgele yerleşim tohumu. Aynı tohum aynı çevreyi üretir.")]
    public int seed = 417;

    [Header("Dış zemin")]
    public Color groundColor = new Color(0.60f, 0.68f, 0.48f);
    [Tooltip("Terrain kenarından sonra her metrede yükselme (m/m).")]
    public float groundRise = 0.08f;
    [Tooltip("Dış zemindeki yumuşak tepelerin yüksekliği (m).")]
    public float groundHills = 14f;
    [Tooltip("Dış zeminin bittiği yarıçap (m). Kameranın uzak düzlemi 1000 m.")]
    public float groundOuterRadius = 900f;

    [Header("Uzak dağlar (yakından uzağa)")]
    public List<MountainLayer> mountains = new List<MountainLayer>();

    [Header("Orta mesafe")]
    [Tooltip("Level01 tepelerinin (KIT_Hill) kopyaları.")]
    public int hillCount = 12;
    public Vector2 hillRadius = new Vector2(200f, 320f);
    [Tooltip("Uzak orman kümeleri (hafif, yaprak kartsız tepe kümeleri).")]
    public int forestCount = 10;
    public Vector2 forestRadius = new Vector2(160f, 330f);
    [Range(0f, 1f)] public float forestPinkShare = 0.65f;
    public Color forestPink = new Color(0.96f, 0.70f, 0.80f);
    public Color forestGreen = new Color(0.30f, 0.42f, 0.32f);
    [Tooltip("Terrain'in kare kenarı boyunca orman şeridi (dış zeminle eki gizler).")]
    public bool seamForest = true;

    [Header("Köyler")]
    public List<Village> villages = new List<Village>();
    public Color windowGlow = new Color(1f, 0.70f, 0.38f);

    [Header("Sakura kuşağı (güvenlik duvarının dışı, Level01 uzak sakura modelleri)")]
    public int sakuraBeltCount = 24;
    public Vector2 sakuraBeltRadius = new Vector2(124f, 150f);
    public Vector2 sakuraBeltScale = new Vector2(0.5f, 0.8f);

    [Header("Oynanabilir sınır")]
    [Tooltip("Ön sıra: kaya kümeleri, budanmış çalılar, bambu ve bahçe duvarları; aralarında boşluk bırakılır.")]
    public float barrierFrontRadius = 108f;
    [Tooltip("Arka sıra: görünmez güvenlik duvarının (118 m) üstüne denk gelir; top duvara değmeden bir kaya, çalı ya da bambuya çarpar.")]
    public float barrierBackRadius = 118.5f;
    [Tooltip("Ön sıradaki bahçe duvarı sayısı (ara ara).")]
    public int wallSegments = 6;
    [Range(0f, 1f)] public float rockShare = 0.45f;
    [Range(0f, 1f)] public float shrubShare = 0.35f;
    [Tooltip("Mevcut süsleme objelerine (Arena_Dressing) bu mesafeden (m) yakın sınır öğesi konmaz.")]
    public float avoidRadius = 7f;
    public Color shrubGreen = new Color(0.27f, 0.42f, 0.24f);
    public Color shrubPink = new Color(0.93f, 0.56f, 0.70f);
    public Color bambooLeaf = new Color(0.47f, 0.60f, 0.27f);

    public void FillDefaults()
    {
        mountains = new List<MountainLayer>
        {
            new MountainLayer { radiusMin = 300f, radiusMax = 390f, heightMin = 35f, heightMax = 75f, count = 16, color = new Color(0.46f, 0.56f, 0.56f), haze = 0.35f },
            new MountainLayer { radiusMin = 470f, radiusMax = 560f, heightMin = 70f, heightMax = 130f, count = 14, color = new Color(0.58f, 0.58f, 0.72f), haze = 0.45f },
            new MountainLayer { radiusMin = 650f, radiusMax = 760f, heightMin = 110f, heightMax = 190f, count = 12, color = new Color(0.82f, 0.71f, 0.82f), haze = 0.65f },
        };
        villages = new List<Village>
        {
            new Village { angle = 300f, radius = 225f, houses = 12, pagoda = true },   // gün batımı yönünde siluet
            new Village { angle = 65f, radius = 245f, houses = 9 },
            new Village { angle = 165f, radius = 260f, houses = 8 },
        };
    }

    void Reset() => FillDefaults();
}
