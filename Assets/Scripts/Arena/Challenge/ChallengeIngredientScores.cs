using System;
using UnityEngine;

/// <summary>
/// Challenge malzemeleri: nadirlik ve temel puan (Assets/Settings/Arena/ChallengeIngredientScores.asset). Yalnız Challenge okur.
/// ChallengeSettings.ingredientScores atanınca listedeki her malzeme tariften bağımsız toplanır: ilk toplama puan ve topping,
/// tekrarlar yalnız puan verir. Temel puan nadirlik tablosundan gelir; zorluk ve efekt çarpanları ChallengeScoring.Ingredient'ta
/// eskisi gibi uygulanır. Listede olmayan malzeme eski kurala (tarif + ingredientScore) uyar.
/// </summary>
[CreateAssetMenu(fileName = "ChallengeIngredientScores", menuName = "Temari/SE417/Challenge Ingredient Scores")]
public class ChallengeIngredientScores : ScriptableObject
{
    [Serializable]
    public class RarityScore
    {
        public CollectibleRarity rarity;
        [Min(0)] public int score;
    }

    [Serializable]
    public class Entry
    {
        public Ingredient ingredient;
        public CollectibleRarity rarity;
    }

    [Tooltip("Nadirlik başına temel puan (zorluk çarpanından önce).")]
    public RarityScore[] rarityScores = new RarityScore[0];
    [Tooltip("Tariften bağımsız toplanabilen malzemeler ve nadirlikleri.")]
    public Entry[] ingredients = new Entry[0];

    public bool Contains(Ingredient ingredient) => Find(ingredient) != null;

    /// <summary>Malzemenin nadirliği ve temel puanı. Malzeme listede yoksa ya da nadirliğin puanı yoksa false.</summary>
    public bool TryGet(Ingredient ingredient, out CollectibleRarity rarity, out int baseScore)
    {
        rarity = CollectibleRarity.Common;
        baseScore = 0;
        Entry e = Find(ingredient);
        if (e == null) return false;
        rarity = e.rarity;
        return TryGetRarityScore(e.rarity, out baseScore);
    }

    public bool TryGetRarityScore(CollectibleRarity rarity, out int score)
    {
        if (rarityScores != null)
            foreach (RarityScore r in rarityScores)
                if (r != null && r.rarity == rarity) { score = r.score; return true; }
        score = 0;
        return false;
    }

    Entry Find(Ingredient ingredient)
    {
        if (ingredient == null || ingredients == null) return null;
        foreach (Entry e in ingredients)
            if (e != null && e.ingredient == ingredient) return e;
        return null;
    }
}
