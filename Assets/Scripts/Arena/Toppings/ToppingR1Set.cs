using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>R1 kompozisyonunun katmanı (Placement.json "layer").</summary>
public enum ToppingR1Layer { Main, Underlay, Garnish, Ribbon }

/// <summary>
/// R1 parçalarının pirinç kafesine bağlanma yolu (Aşama 3 karşılaştırması; mimari henüz seçilmedi).
/// PerVertex (A): her köşe TemariSoftBody'de deforme edilir. PerPiece (B): her parça katı kalır, kafesteki üç bağ noktasına
/// göre taşınır ve döndürülür. Hybrid (C): geniş açılı parçalar ve şeritler köşe başına, küçük parçalar katı.
/// </summary>
public enum ToppingDeformMode { PerVertex, PerPiece, Hybrid }

[Serializable]
public class ToppingR1Entry
{
    [Tooltip("R1 malzeme adı (Placement.json 'asset'), ör. Avocado.")]
    public string key;
    [Tooltip("Bu kompozisyonu açan malzeme. Boşsa yalnız ön izleme ve testte gösterilir.")]
    public Ingredient ingredient;
    public ToppingR1Layer layer;
    [Tooltip("A, B, C varyant prefab'ları (kök pirinç merkezinde, R1 birimi: pirinç yarıçapı = 1).")]
    public GameObject[] variants = new GameObject[3];
    [Tooltip("Yalnız bilgi: Placement.json ölçüleri (A varyantı).")]
    public float polarCapDegrees, maxRadius;
    public int splitVertices;
}

[Serializable]
public class ToppingR1Join
{
    [Tooltip("Placement.json shared_wraps kimliği, ör. EQ_nc.")]
    public string key;
    [Tooltip("Bu birleşik kökün yerini tuttuğu şerit malzemeleri (ToppingR1Entry.key).")]
    public string[] members = new string[0];
    public GameObject prefab;
}

/// <summary>
/// SE417 Challenge: Temari 15 Production R1 kompozisyonları (Aşama 3, deneysel). Varlıklar ve prefab'lar
/// Temari > SE417 > Toppings > Import R1 ile kurulur; R1 kaynak geometrisi değiştirilmez.
/// Yalnız ChallengeR1Toppings okur; ToppingLayoutSettings.r1 boşsa hiçbir şey değişmez. Değerler geçicidir.
/// </summary>
[CreateAssetMenu(fileName = "ToppingR1Set", menuName = "Temari/SE417/Topping R1 Set")]
public class ToppingR1Set : ScriptableObject
{
    [Tooltip("Kaynak paket sürümü (Placement.json 'version').")]
    public string sourceVersion;
    public List<ToppingR1Entry> entries = new List<ToppingR1Entry>();
    public List<ToppingR1Join> joins = new List<ToppingR1Join>();

    [Header("Yerleşim (Aşama 3: yazıldığı yönde, katmanlı)")]
    [Tooltip("Gösterilen varyant: 0 = A, 1 = B, 2 = C. Toplama sırasından bağımsızdır.")]
    [Range(0, 2)] public int variantIndex;
    [Tooltip("R1 birim yarıçapının karşılığı: pirinç dinlenme köşelerinin merkeze uzaklıklarının bu yüzdeliği. " +
             "0.99: alt yüzey tane uçlarına en fazla ~%1,4 R gömülür, havada kalmaz (Aşama 3 ölçümü).")]
    [Range(0f, 1f)] public float riceRadiusPercentile = 0.99f;
    [Tooltip("Ölçülen pirinç yarıçapına çarpan (kompozisyonun pirince oturuşu bununla ayarlanır).")]
    [Range(0.8f, 1.3f)] public float radiusScale = 1f;

    [Header("Deformasyon (karşılaştırma)")]
    public ToppingDeformMode deformMode = ToppingDeformMode.PerVertex;
    [Tooltip("Hybrid: parçanın merkezinden açısal yarı genişliği bunu aşarsa köşe başına deforme edilir (derece).")]
    [Range(5f, 90f)] public float hybridPerVertexDegrees = 60f;
    [Tooltip("Hybrid: şerit katmanı her zaman köşe başına.")]
    public bool hybridRibbonsPerVertex = true;

    public ToppingR1Entry Find(Ingredient ingredient)
    {
        if (ingredient == null) return null;
        foreach (ToppingR1Entry e in entries) if (e != null && e.ingredient == ingredient) return e;
        return null;
    }

    public ToppingR1Entry Find(string key)
    {
        foreach (ToppingR1Entry e in entries) if (e != null && e.key == key) return e;
        return null;
    }
}
