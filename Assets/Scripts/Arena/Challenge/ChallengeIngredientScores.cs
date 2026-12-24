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
        [Tooltip("HUD puan bildiriminde malzeme adı ve puanın rengi.")]
        public Color color = Color.white;
    }

    [Serializable]
    public class Entry
    {
        public Ingredient ingredient;
        public CollectibleRarity rarity;
        [Tooltip("HUD puan bildirimindeki küçük ikon (R1 modelinden: Temari > SE417 > Toppings > Render R1 Ingredient Icons). Boşsa ikon yok.")]
        public Sprite icon;
    }

    [Tooltip("Nadirlik başına temel puan (zorluk çarpanından önce).")]
    public RarityScore[] rarityScores = new RarityScore[0];
    [Tooltip("Tariften bağımsız toplanabilen malzemeler ve nadirlikleri.")]
    public Entry[] ingredients = new Entry[0];

    [Header("HUD puan bildirimi")]
    [Tooltip("Malzeme bildiriminin ekranda kalma süresi (s); son kısmında söner.")]
    [Min(0.1f)] public float popupSeconds = 1.5f;
    [Tooltip("Bildirimdeki ikonun boyutu (HUD pikseli).")]
    [Min(8f)] public float iconSize = 24f;

    /// <summary>Bildirim için ikon ve nadirlik rengi. Malzeme listede yoksa false.</summary>
    public bool TryGetDisplay(Ingredient ingredient, out Sprite icon, out Color color)
    {
        icon = null;
        color = Color.white;
        Entry e = Find(ingredient);
        if (e == null) return false;
        icon = e.icon;
        if (rarityScores != null)
            foreach (RarityScore r in rarityScores)
                if (r != null && r.rarity == e.rarity) { color = r.color; break; }
        return true;
    }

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
