using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// GDD slayt 15'teki "Order Manager": sipariş fişini tutar, toplananları sayar,
/// tarif bitince tabağı aktifleştiren olayı yayınlar.
/// Sahnede boş bir objeye eklenir (her sahnede bir tane).
/// </summary>
public class OrderManager : MonoBehaviour
{
    public static OrderManager Instance { get; private set; }

    [SerializeField] Recipe recipe;

    public Recipe Recipe => recipe;
    /// <summary>Tüm malzemeler toplandı mı?</summary>
    public bool IsComplete { get; private set; }
    /// <summary>Sipariş tabağa teslim edildi mi?</summary>
    public bool IsDelivered { get; private set; }

    /// <summary>Tarife sayılan bir malzeme toplandığında çağrılır.</summary>
    public event Action<Ingredient> IngredientCollected;
    /// <summary>Tarif tamamlandığında çağrılır (tabak aktifleşir).</summary>
    public event Action OrderCompleted;
    /// <summary>Top aktif tabağa girdiğinde çağrılır (kazanma).</summary>
    public event Action OrderDelivered;

    /// <summary>
    /// İsteğe bağlı ek koşul (Challenge Mode: hedef skor). Atanmışsa tarif ancak bu da true dönünce tamamlanır;
    /// koşul değişince Reevaluate() çağrılır. Boşsa davranış orijinaldir.
    /// </summary>
    public Func<bool> CompletionGate { get; set; }

    /// <summary>
    /// İsteğe bağlı kanca (varsayılan false = orijinal davranış: fazla malzeme sayılmaz, pickup yerinde kalır).
    /// Challenge Mode açar: tarifte olan ama zaten yeterince toplanmış bir malzeme yine alınır, sayıma eklenmez,
    /// IngredientRepeated yayınlanır (puan ChallengeManager'dan gelir). Tarif ve tamamlanma değişmez.
    /// </summary>
    public bool AcceptRepeats { get; set; }
    /// <summary>AcceptRepeats açıkken tarife zaten yetecek kadar sayılmış bir malzeme tekrar alındığında.</summary>
    public event Action<Ingredient> IngredientRepeated;
    /// <summary>AcceptRepeats ile alınan tekrarların sayısı (malzeme başına).</summary>
    public int Repeats(Ingredient ingredient) => repeats.TryGetValue(ingredient, out int n) ? n : 0;
    readonly Dictionary<Ingredient, int> repeats = new Dictionary<Ingredient, int>();

    /// <summary>
    /// İsteğe bağlı kanca (varsayılan null = orijinal davranış: tarifte olmayan malzeme alınmaz). Challenge Mode atar:
    /// tarifte olmayan ve bu filtreden geçen malzemenin ilk toplanışı sayılır ve IngredientCollected yayınlanır (topping,
    /// ses, HUD), sonrakiler IngredientRepeated yayınlar. Tarif, sipariş sayımı ve tamamlanma koşulu değişmez.
    /// </summary>
    public Func<Ingredient, bool> OutsideRecipeFilter { get; set; }

    readonly Dictionary<Ingredient, int> collected = new Dictionary<Ingredient, int>();

    /// <summary>Tarif ve ek koşul sağlandıysa siparişi tamamlar (tabak aktifleşir).</summary>
    public void Reevaluate()
    {
        if (IsComplete || IsDelivered || recipe == null || !CheckComplete()) return;
        IsComplete = true;
        OrderCompleted?.Invoke();
    }

    /// <summary>Tarifteki tüm malzemeler toplandı mı (ek koşuldan bağımsız)?</summary>
    public bool RecipeCollected => recipe != null && CheckIngredients();

    void Awake()
    {
        Instance = this;
        if (recipe == null) Debug.LogError("OrderManager: Recipe alanı boş.", this);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public int Required(Ingredient ingredient) => recipe == null ? 0 : recipe.Required(ingredient);

    public int Collected(Ingredient ingredient) =>
        collected.TryGetValue(ingredient, out int n) ? n : 0;

    /// <summary>
    /// Malzeme tarifte gerekiyorsa sayar ve true döner.
    /// Tarifte yoksa ya da yeterince toplandıysa hiçbir şey yapmaz, false döner (GDD slayt 8).
    /// </summary>
    public bool TryCollect(Ingredient ingredient)
    {
        if (recipe == null || ingredient == null || IsDelivered) return false;

        int need = Required(ingredient);
        int have = Collected(ingredient);
        // Tarifte olmayan malzeme (yalnız OutsideRecipeFilter atanmışsa): ilk toplama sayılır, sonrakiler tekrardır.
        if (need <= 0 && OutsideRecipeFilter != null && OutsideRecipeFilter(ingredient))
        {
            if (have > 0)
            {
                repeats[ingredient] = Repeats(ingredient) + 1;
                IngredientRepeated?.Invoke(ingredient);
                return true;
            }
            need = 1;
        }
        if (have >= need)
        {
            if (!AcceptRepeats || need <= 0) return false;
            repeats[ingredient] = Repeats(ingredient) + 1;
            IngredientRepeated?.Invoke(ingredient);
            return true;
        }

        collected[ingredient] = have + 1;
        IngredientCollected?.Invoke(ingredient);

        if (!IsComplete && CheckComplete())
        {
            IsComplete = true;
            OrderCompleted?.Invoke();
        }
        return true;
    }

    /// <summary>Tabak çağırır. Tarif tamamsa siparişi teslim eder ve true döner.</summary>
    public bool TryDeliver()
    {
        if (!IsComplete || IsDelivered) return false;
        IsDelivered = true;
        OrderDelivered?.Invoke();
        return true;
    }

    /// <summary>
    /// Yalnız test modları için: tarifi toplamadan tamamlanmış sayar, tabak aktifleşir (OrderCompleted yayınlanır).
    /// </summary>
    public void CompleteForTesting()
    {
        if (IsComplete || IsDelivered) return;
        IsComplete = true;
        OrderCompleted?.Invoke();
    }

    bool CheckComplete() => CheckIngredients() && (CompletionGate == null || CompletionGate());

    bool CheckIngredients()
    {
        foreach (Recipe.Entry e in recipe.ingredients)
        {
            if (e == null || e.ingredient == null) continue;
            if (Collected(e.ingredient) < Required(e.ingredient)) return false;
        }
        return true;
    }
}
