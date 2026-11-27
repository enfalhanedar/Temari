using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç atışının hedef yardımının seçebileceği canlılar (karides, Wasabi, ileride yengeç).
/// Uygulayan bileşen OnEnable'da RiceTargets.Register, OnDisable'da RiceTargets.Unregister çağırır.
/// </summary>
public interface IRiceAimTarget
{
    /// <summary>Nişan alınacak nokta (gövdenin ortası).</summary>
    Vector3 AimPoint { get; }
    /// <summary>
    /// Nişan noktasının verilen süre (s) sonraki tahmini konumu; atış, hedefin varacağı yere göre hesaplanır.
    /// Hareketini bilen hedef bunu kendisi söyler (ör. karides sıçramasının bittiği yerde durur).
    /// </summary>
    Vector3 PredictAimPoint(float seconds);
}

/// <summary>Sahnedeki etkin hedeflerin listesi. Her atışta sahneyi taramamak için.</summary>
public static class RiceTargets
{
    static readonly List<IRiceAimTarget> all = new List<IRiceAimTarget>();

    public static IReadOnlyList<IRiceAimTarget> All => all;

    public static void Register(IRiceAimTarget target)
    {
        if (target != null && !all.Contains(target)) all.Add(target);
    }

    public static void Unregister(IRiceAimTarget target) => all.Remove(target);
}
