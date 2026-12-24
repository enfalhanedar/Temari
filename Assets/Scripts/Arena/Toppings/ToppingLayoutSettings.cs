using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Bölge başına görünür benzersiz kompozisyon sayısı.</summary>
[Serializable]
public struct ToppingCapacities
{
    [Min(0)] public int northPole;
    [Min(0)] public int upperBand;
    [Min(0)] public int equator;
    [Min(0)] public int lowerBand;
    [Min(0)] public int southPole;

    public static ToppingCapacities Default => new ToppingCapacities { northPole = 2, upperBand = 3, equator = 2, lowerBand = 3, southPole = 2 };

    public override string ToString() => $"{northPole}/{upperBand}/{equator}/{lowerBand}/{southPole}";
}

/// <summary>
/// SE417 Challenge akıllı küresel topping sistemi ayarları (Settings/Arena/ToppingLayout_Arena.asset).
/// Yalnız ChallengeTemariToppings okur. Açılar derece, süreler saniyedir. Değerler geçicidir.
/// </summary>
[CreateAssetMenu(fileName = "ToppingLayout", menuName = "Temari/SE417/Topping Layout Settings")]
public class ToppingLayoutSettings : ScriptableObject
{
    [Tooltip("Sistemdeki kompozisyonlar. Sıra, aynı nadirlik ve öncelikteki kompozisyonların ve bölge içi yuvaların sırasıdır.")]
    public List<ToppingDefinition> catalogue = new List<ToppingDefinition>();

    [Tooltip("İsteğe bağlı (Aşama 3, deneysel): atanırsa Temari 15 R1 kompozisyonları gösterilir (ChallengeR1Toppings); " +
             "katalog ve bölge ayarları o zaman kullanılmaz. Boşsa prototip yolu aynı kalır.")]
    public ToppingR1Set r1;

    [Header("Kapasite (benzersiz kompozisyon)")]
    public ToppingCapacities capacities = ToppingCapacities.Default;

    [Header("Bölgeler")]
    [Tooltip("Yüzey bantlarının en düşük enlemi. Sargı varsa bant, sargının üstünde regionGap kalacak kadar kutba kayar.")]
    [Range(20f, 70f)] public float bandLatitude = 42f;
    [Tooltip("Yüzey bantlarının en yüksek enlemi.")]
    [Range(45f, 85f)] public float maxBandLatitude = 66f;
    [Tooltip("Alt bant yuvalarının üst banda göre kaydırması (üst üste gelmesinler).")]
    public float lowerBandAzimuthOffset = 60f;
    [Tooltip("Komşu kompozisyonlar arasındaki en az boşluk (derece).")]
    [Range(0f, 15f)] public float regionGap = 3f;
    [Tooltip("Komşular sığmazsa uygulanabilecek en küçük açısal ölçek. Malzemeler bundan fazla küçültülmez.")]
    [Range(0.5f, 1f)] public float minFitScale = 0.85f;

    [Header("Pirinç yüzeyi")]
    [Tooltip("Pirinç zarfının hücre boyutu (derece). Kompozisyonlar zarfın üstündeki yüksekliklerini korur.")]
    [Range(3f, 15f)] public float envelopeCellDegrees = 6f;
    [Tooltip("Kompozisyonun en alt köşesi ile en yüksek pirinç tanesi arasında bırakılan boşluk (m).")]
    [Min(0f)] public float riceClearance = 0.001f;
    [Tooltip("Tane uçları kompozisyonu deliyorsa delinen yer en fazla bu kadar dışa kaldırılır (m). 0 = kapalı.")]
    [Min(0f)] public float maxRiceLift = 0.006f;
    [Tooltip("Yerel kaldırmanın yumuşak düşüş yarıçapı (derece). Büyük değer daha düz, küçük değer tanelere daha sıkı oturur.")]
    [Range(1f, 20f)] public float grainLiftRadius = 7f;

    [Header("Geçiş")]
    [Tooltip("Kompozisyon yeni yerine giderken önce küçülür (s)...")]
    [Min(0f)] public float scaleOutSeconds = 0.14f;
    [Tooltip("...sonra yeni yerinde büyür (s). İlk görünüş de böyle büyür.")]
    [Min(0f)] public float scaleInSeconds = 0.22f;

    public int IndexOf(ToppingDefinition d) => catalogue.IndexOf(d);

    public ToppingDefinition Find(Ingredient ingredient)
    {
        if (ingredient == null) return null;
        foreach (ToppingDefinition d in catalogue) if (d != null && d.ingredient == ingredient) return d;
        return null;
    }
}
