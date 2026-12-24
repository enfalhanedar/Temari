using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class ToppingR1TemplatePlacement
{
    [Tooltip("R1 malzeme adı (ToppingR1Entry.key).")]
    public string key;
    [Tooltip("Astra'nın parçasına en yakın R1 varyantı: 0 = A, 1 = B, 2 = C (parça sayısı, sonra sınır kutusu).")]
    [Range(0, 2)] public int variant;
    [Tooltip("Kökün pirinç merkezi etrafındaki dönüşü (Unity kök uzayı). R1 ve Astra parçaları kutupta yazılmıştır; dönüş doğrudan uygulanır.")]
    public Quaternion rotation = Quaternion.identity;
}

[Serializable]
public class ToppingR1TemplateReference
{
    [Tooltip("Astra referansı, ör. Set15.")]
    public string name;
    public List<ToppingR1TemplatePlacement> placements = new List<ToppingR1TemplatePlacement>();

    public ToppingR1TemplatePlacement Find(string key)
    {
        foreach (ToppingR1TemplatePlacement p in placements) if (p != null && p.key == key) return p;
        return null;
    }
}

[Serializable]
public class ToppingR1BeltYaw
{
    [Tooltip("Şerit ya da birleşik kök anahtarı (ör. EQ_nc).")]
    public string key;
    [Tooltip("Kutup ekseni etrafında dönüş (derece): R1'in yazılan şerit dikişini Astra referansındaki yere getirir.")]
    public float yaw;
}

[Serializable]
public class ToppingR1Priority
{
    public string key;
    [Tooltip("Örtüşmede üstte kalma sırası: büyük olan üstte (alttakinin üstüne oturacak kadar dışa kalkar).")]
    public int priority;
}

/// <summary>
/// SE417 Challenge: Astra V3 onaylı kompozisyonları (Set06, Set09, Set12, Set15) R1 yerleşim şablonu olarak.
/// Değerler Astra'nın Blender dosyasından (Temari_Review.blend, V3 yerleşimleri) okunmuştur; katı yuva değildir:
/// ToppingR1TemplateLayout herhangi bir kümeyi bu şablonlardan uyarlar. ToppingR1Set.templates boşsa eski yerleşim çalışır.
/// </summary>
[CreateAssetMenu(fileName = "ToppingR1Templates", menuName = "Temari/SE417/Topping R1 Templates")]
public class ToppingR1Templates : ScriptableObject
{
    [Tooltip("Kaynak (bilgi).")]
    public string source;
    public List<ToppingR1TemplateReference> references = new List<ToppingR1TemplateReference>();
    public List<ToppingR1BeltYaw> beltYaw = new List<ToppingR1BeltYaw>();

    [Header("Uyarlama")]
    [Tooltip("Üst halka enlemi, halkadaki kompozisyon sayısına göre (indeks 0 = 1 kompozisyon; son değer büyük sayılar için). Astra: 1 → ~80°, 3–4 → ~47°.")]
    public float[] upperLatitudeByCount = { 78f, 60f, 48f, 47f };
    [Tooltip("Alt halka enlemi (pozitif derece, güneye). Astra: 1 → ~67°, 2 → ~55°, 3+ → ~47°.")]
    public float[] lowerLatitudeByCount = { 66f, 55f, 47f, 46f };
    [Tooltip("Kutupta bağımsız bir garnitür varsa tek kompozisyonlu halka bu sayı kadar kalabalık sayılır (kutup açık kalsın).")]
    [Range(1, 4)] public int poleOccupiedCount = 2;
    [Tooltip("Komşu ana kompozisyonların doğal kenar örtüşmesi (derece; Astra'nın kendi şablonlarındaki en kötü örtüşme ölçülerek seçildi). Bunu aşan örtüşmede önce varyant, sonra ölçek uyarlanır.")]
    [Range(0f, 40f)] public float naturalOverlap = 18f;
    [Tooltip("Alt katman (shiso) bir ana kompozisyonun altına bu kadar fazla girebilir (derece).")]
    [Range(0f, 40f)] public float underlayExtraOverlap = 15f;
    [Tooltip("Ana kompozisyonun açısal ölçeği bundan küçülmez (tam boy öncelikli).")]
    [Range(0.5f, 1f)] public float minScale = 0.85f;
    [Tooltip("Garnitür, şablondaki eşine bu açıdan yakınsa (derece) eşinin üstünde taşınır (ör. Kinpaku → Maguro, Set06 Ikura → Salmon).")]
    [Range(0f, 45f)] public float hostedGarnishAngle = 25f;
    [Tooltip("Yarımküreler arasındaki ana kompozisyon sayısı farkı bunu aşarsa en küçük kompozisyon diğer yarımküreye geçer.")]
    [Range(1, 4)] public int maxHemisphereImbalance = 1;

    [Header("Katman oturması")]
    public List<ToppingR1Priority> priorities = new List<ToppingR1Priority>();
    [Tooltip("Örtüşen bölgede üstteki kompozisyonun alt köşelerinin bu yüzdeliği alttakinin üstüne gelecek kadar dışa kalkar.")]
    [Range(0.1f, 1f)] public float overlapSeatPercentile = 0.5f;
    [Tooltip("Örtüşmeden doğan dışa kaldırma üst sınırı (kompozisyonun geri kalanı havada kalmasın).")]
    [Range(1f, 1.2f)] public float maxOverlapLift = 1.05f;

    public int Priority(string key, ToppingR1Layer layer)
    {
        foreach (ToppingR1Priority p in priorities) if (p != null && p.key == key) return p.priority;
        switch (layer)
        {
            case ToppingR1Layer.Underlay: return 0;
            case ToppingR1Layer.Ribbon: return 1;
            case ToppingR1Layer.Garnish: return 8;
            default: return 4;
        }
    }

    public float BeltYaw(string key)
    {
        foreach (ToppingR1BeltYaw b in beltYaw) if (b != null && b.key == key) return b.yaw;
        return 0f;
    }

    public static float ByCount(float[] table, int n)
    {
        if (table == null || table.Length == 0) return 47f;
        return table[Mathf.Clamp(n - 1, 0, table.Length - 1)];
    }
}
