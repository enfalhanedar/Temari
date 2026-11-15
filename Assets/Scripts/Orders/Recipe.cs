using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bir level'ın siparişi: hangi malzemeden kaç tane ve süre sınırı.
/// Oluşturmak için: Project'te sağ tık > Create > Temari > Recipe
/// </summary>
[CreateAssetMenu(fileName = "Recipe", menuName = "Temari/Recipe")]
public class Recipe : ScriptableObject
{
    [Tooltip("Sipariş ekranında görünen yemek adı.")]
    public string dishName = "Shrimp Temari";
    [Tooltip("Süre sınırı (s). GDD: Level 1 için 60")]
    public float timeLimit = 60f;
    [Tooltip("İsteğe bağlı: bu yemeğin tam modeli (pirinç + ToppingPart işaretli malzeme parçaları). " +
             "Boşsa topun üstünde renkli yer tutucular kullanılır.")]
    public GameObject dishPrefab;
    public List<Entry> ingredients = new List<Entry>();

    [Serializable]
    public class Entry
    {
        public Ingredient ingredient;
        [Min(1)] public int count = 1;
    }

    /// <summary>Bu malzemeden kaç tane gerekiyor (tarifte yoksa 0).</summary>
    public int Required(Ingredient ingredient)
    {
        int total = 0;
        foreach (Entry e in ingredients)
            if (e != null && e.ingredient == ingredient) total += Mathf.Max(1, e.count);
        return total;
    }

    /// <summary>Tarifteki toplam parça sayısı.</summary>
    public int TotalCount
    {
        get
        {
            int total = 0;
            foreach (Entry e in ingredients)
                if (e != null && e.ingredient != null) total += Mathf.Max(1, e.count);
            return total;
        }
    }
}
