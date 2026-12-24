using UnityEngine;

/// <summary>
/// Challenge skor hesabı (saf; sahneye, singleton'a ya da zamana bağlı değil). ChallengeManager puanları buradan alır;
/// testler aynı fonksiyonları doğrudan çağırır. Çarpma sırası ve yuvarlama (Mathf.RoundToInt) eski satır içi hesapla
/// birebir aynıdır: değiştirmek skor dengesini değiştirir.
/// </summary>
public static class ChallengeScoring
{
    /// <summary>
    /// Bir toplanabilirin puanı. Çarpan = preset × efekt. Temel puan ve ilk bulma bonusu ayrı ayrı yuvarlanıp toplanır.
    /// Bonus yalnız bu türün ilk toplanışında ve bonus 0'dan büyükse verilir.
    /// </summary>
    public static int Collectible(int score, int firstFindBonus, bool firstOfType, float presetMultiplier, float effectMultiplier,
                                  out bool bonusAwarded)
    {
        float mul = presetMultiplier * effectMultiplier;
        int points = Mathf.RoundToInt(score * mul);
        bonusAwarded = firstOfType && firstFindBonus > 0;
        if (bonusAwarded) points += Mathf.RoundToInt(firstFindBonus * mul);
        return points;
    }

    /// <summary>Sipariş malzemesi puanı: (puan × preset) × efekt, tek yuvarlama.</summary>
    public static int Ingredient(int ingredientScore, float presetMultiplier, float effectMultiplier) =>
        Mathf.RoundToInt(ingredientScore * presetMultiplier * effectMultiplier);

    /// <summary>Tam set bonusu: yalnız preset çarpanı (efekt çarpanı uygulanmaz).</summary>
    public static int FullSet(int fullSetBonus, float presetMultiplier) =>
        Mathf.RoundToInt(fullSetBonus * presetMultiplier);

    /// <summary>Teslim bonusunun süre kısmı: kalan saniye × saniye başına puan, yuvarlanır.</summary>
    public static int DeliveryTime(float timeLeft, float timeBonusPerSecond) =>
        Mathf.RoundToInt(timeLeft * timeBonusPerSecond);

    /// <summary>Teslim bonusunun kalp kısmı: kalan kalp × kalp başına puan.</summary>
    public static int DeliveryHearts(int hearts, int heartBonus) => hearts * heartBonus;
}
