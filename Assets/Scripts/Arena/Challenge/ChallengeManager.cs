using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Challenge Mode oturumu (yalnız SE417 arenası). Seçili zorluğun preset'ini uygular (süre, kalp, düşmanlar),
/// skoru tutar ve hedefleri denetler:
/// - Toplama hedefi: sipariş fişindeki malzemeler (OrderManager).
/// - Skor hedefi: preset'in targetScore'u. İkisi tamamlanınca tabak açılır (OrderManager.CompletionGate).
/// Kazanma, kaybetme ve tekrar mevcut GameManager akışıdır. Sonuç ekranı metnini EndScreenView'a bu verir.
/// </summary>
[DefaultExecutionOrder(50)]
public class ChallengeManager : MonoBehaviour, EndScreenView.ITextProvider
{
    public static ChallengeManager Instance { get; private set; }

    [SerializeField] ChallengeSettings settings;
    [SerializeField] TemariHealth temariHealth;

    public ChallengeDifficulty Difficulty { get; private set; }
    public ChallengeDifficultyPreset Preset { get; private set; }
    public int Score { get; private set; }
    public int CollectiblesFound { get; private set; }
    public int CollectiblesTotal { get; private set; }
    public int RareFound { get; private set; }
    public int RareTotal { get; private set; }
    public int TypesFound => foundTypes.Count;
    public int TypesTotal => allTypes.Count;
    public bool FullSetAwarded { get; private set; }
    public bool ScoreGoalMet => Preset == null || Score >= Preset.targetScore;
    public bool RecipeGoalMet => Preset == null || !Preset.requireRecipe || (OrderManager.Instance != null && OrderManager.Instance.RecipeCollected);
    public int DeliveryBonus { get; private set; }
    /// <summary>Oyun başında doğan wasabi sayısı.</summary>
    public int WasabiSpawned { get; private set; }
    /// <summary>Oturum ayarları (HUD temayı ve öğretici içeriğini buradan okur).</summary>
    public ChallengeSettings Settings => settings;

    /// <summary>Skor değişince: (yeni skor, eklenen puan, açıklama).</summary>
    public event Action<int, int, string> ScoreChanged;
    /// <summary>İki hedef de tamamlanıp tabak açılınca.</summary>
    public event Action GoalsMet;
    /// <summary>Bir toplanabilir alındı: (toplanabilir, kazandırdığı puan, türün ilk bulunuşu mu). Ses/VFX ve HUD için.</summary>
    public event Action<ChallengeCollectible, int, bool> CollectibleCollected;
    /// <summary>Skor hedefine ilk kez ulaşıldı (tarif eksik olabilir).</summary>
    public event Action ScoreGoalReached;
    /// <summary>Dört türün hepsi bulundu (tam set bonusu).</summary>
    public event Action FullSetCompleted;

    bool scoreGoalAnnounced;

    readonly HashSet<CollectibleDefinition> foundTypes = new HashSet<CollectibleDefinition>();
    readonly HashSet<CollectibleDefinition> allTypes = new HashSet<CollectibleDefinition>();
    readonly List<ChallengeWasabiSpawn> spawns = new List<ChallengeWasabiSpawn>();
    bool goalsAnnounced;

    void Awake()
    {
        Instance = this;
        if (settings == null) { Debug.LogError("ChallengeManager: Settings alanı boş.", this); enabled = false; return; }
        Difficulty = ChallengeDifficultySelection.Current;
#if UNITY_EDITOR
        // Test zorlaması yalnız arena editörde doğrudan açıldığında; menüden açılan oturumda menünün seçimi geçerlidir.
        if (settings.overrideDifficultyInEditor && !ChallengeLaunch.FromMenu) Difficulty = settings.editorDifficulty;
#endif
        Preset = settings.Get(Difficulty);

        if (temariHealth == null) temariHealth = FindObjectOfType<TemariHealth>();
        if (temariHealth != null)
        {
            temariHealth.ConfigureMaxHearts(Preset.hearts);
            temariHealth.ConfigureInvulnerability(Preset.invulnerableSeconds);
        }

        // Zorluğa göre toplanabilirler.
        foreach (ChallengeCollectible c in FindObjectsOfType<ChallengeCollectible>(true))
        {
            bool on = c.AvailableOn(Difficulty) && c.Definition != null;
            c.gameObject.SetActive(on);
            if (!on) continue;
            CollectiblesTotal++;
            allTypes.Add(c.Definition);
            if (c.Definition.countsAsRareReward) RareTotal++;
        }
        ChallengeCollectible.Collected += OnCollected;
        EndScreenView.TextProvider = this;
        gameObject.AddComponent<ChallengeResults>();

        if (settings.feedback != null) gameObject.AddComponent<ChallengeFeedback>().Bind(settings.feedback);
        // Pause → Settings ekranına SE417 seçenekleri (Invert Y, grafik, çözünürlük, tam ekran).
        SE417SettingsOptions.Install(FindObjectOfType<SettingsView>(true));
        // Öğretici, hedef kartı ve pause › Controls (ChallengeHUD'un temasıyla; bir kare sonra, HUD ve oyuncu kurulunca).
        if (settings.tutorial != null) StartCoroutine(InstallTutorial());
    }

    System.Collections.IEnumerator InstallTutorial()
    {
        yield return null;
        ChallengeHUD hud = FindObjectOfType<ChallengeHUD>();
        if (hud != null && hud.Theme != null) gameObject.AddComponent<ChallengeTutorial>().Bind(this, settings.tutorial, hud.Theme);
    }

    void Start()
    {
        if (!enabled) return;
        GameManager game = GameManager.Instance;
        if (game != null) game.SetTimeLeft(Preset.timeLimit);

        OrderManager order = OrderManager.Instance;
        if (order != null)
        {
            order.CompletionGate = () => ScoreGoalMet;
            order.IngredientCollected += OnIngredient;
            order.OrderCompleted += OnOrderCompleted;
            order.OrderDelivered += OnDelivered;
        }

        spawns.AddRange(FindObjectsOfType<ChallengeWasabiSpawn>());
        spawns.Sort((a, b) => a.Priority.CompareTo(b.Priority));
        int count = 0;
        foreach (ChallengeWasabiSpawn s in spawns)
        {
            if (count >= Preset.maxWasabi || Difficulty < s.MinDifficulty) continue;
            if (s.Spawn(Preset) != null) count++;
        }
        WasabiSpawned = count;
        // Yol ağı burada, sabit bir anda kurulur: bütün Awake'ler bitmiş, hiçbir Update çalışmamıştır. Böylece doğrudan
        // açılış, menüden açılış ve Retry aynı ağı (ve aynı bake parmak izini) görür. Sonraki WasabiNavigator.Start
        // çağrıları ağı hazır bulur ve yeniden kurmaz.
        foreach (ChallengeWasabiSpawn s in spawns)
        {
            WasabiNavigator nav = s.Spawned != null ? s.Spawned.GetComponentInChildren<WasabiNavigator>() : null;
            if (nav != null) { nav.EnsureNavMesh(); break; }
        }
        Debug.Log($"Challenge: {Preset.displayName} — {Preset.timeLimit:0} s, {Preset.hearts} hearts, target {Preset.targetScore}, " +
                  $"{CollectiblesTotal} collectibles ({RareTotal} rare), {count} wasabi.");
    }

    void OnDestroy()
    {
        ChallengeCollectible.Collected -= OnCollected;
        if (ReferenceEquals(EndScreenView.TextProvider, this)) EndScreenView.TextProvider = null;
        OrderManager order = OrderManager.Instance;
        if (order != null)
        {
            order.IngredientCollected -= OnIngredient;
            order.OrderCompleted -= OnOrderCompleted;
            order.OrderDelivered -= OnDelivered;
            order.CompletionGate = null;
        }
        if (Instance == this) Instance = null;
    }

    void OnCollected(ChallengeCollectible c)
    {
        CollectibleDefinition d = c.Definition;
        if (d == null) return;
        CollectiblesFound++;
        float effect = EffectScoreMultiplier;
        string label = d.displayName;
        bool firstOfType = foundTypes.Add(d);
        int points = ChallengeScoring.Collectible(d.score, d.firstFindBonus, firstOfType, Preset.scoreMultiplier, effect,
                                                  out bool bonusAwarded);
        if (bonusAwarded) label += " · new!";
        if (d.countsAsRareReward) RareFound++;
        AddScore(points, label);
        CollectibleCollected?.Invoke(c, points, firstOfType);

        if (d.grantedEffect != null && GameplayEffectController.Player != null)
            GameplayEffectController.Player.Apply(d.grantedEffect, d);

        if (!FullSetAwarded && allTypes.Count > 1 && foundTypes.Count >= allTypes.Count)
        {
            FullSetAwarded = true;
            AddScore(ChallengeScoring.FullSet(settings.fullSetBonus, Preset.scoreMultiplier), "Full set!");
            FullSetCompleted?.Invoke();
        }
    }

    /// <summary>Etkin oynanış efektlerinin skor çarpanı (efekt yoksa 1). Teslim bonusuna uygulanmaz.</summary>
    static float EffectScoreMultiplier =>
        GameplayEffectController.Player != null ? GameplayEffectController.Player.GetStat(EffectStat.ScoreMultiplier) : 1f;

    void OnIngredient(Ingredient ingredient) =>
        AddScore(ChallengeScoring.Ingredient(settings.ingredientScore, Preset.scoreMultiplier, EffectScoreMultiplier),
                 ingredient != null ? ingredient.displayName : "Ingredient");

    void AddScore(int points, string label)
    {
        if (points == 0) return;
        GameManager game = GameManager.Instance;
        if (game != null && game.State != GameState.Playing) return;      // sonuçtan sonra skor değişmez
        Score += points;
        ScoreChanged?.Invoke(Score, points, label);
        if (!scoreGoalAnnounced && Preset.targetScore > 0 && ScoreGoalMet)
        {
            scoreGoalAnnounced = true;
            ScoreGoalReached?.Invoke();
        }
        OrderManager order = OrderManager.Instance;
        if (order == null) return;
        // Tarif gerekmeyen preset: skor hedefi tek başına tabağı açar.
        if (!Preset.requireRecipe && ScoreGoalMet) order.CompleteForTesting();
        else order.Reevaluate();
    }

    void OnOrderCompleted()
    {
        if (goalsAnnounced) return;
        goalsAnnounced = true;
        GoalsMet?.Invoke();
    }

    // GameManager teslimi bizden önce duyup sonuç ekranını açabilir; bonus iki yoldan da bir kez eklenir.
    bool deliveryCounted;

    void OnDelivered()
    {
        if (deliveryCounted) return;
        deliveryCounted = true;
        GameManager game = GameManager.Instance;
        int time = game != null ? ChallengeScoring.DeliveryTime(game.TimeLeft, Preset.timeBonusPerSecond) : 0;
        int hearts = temariHealth != null ? ChallengeScoring.DeliveryHearts(temariHealth.Hearts, Preset.heartBonus) : 0;
        DeliveryBonus = time + hearts;
        Score += DeliveryBonus;
        ScoreChanged?.Invoke(Score, DeliveryBonus, "Delivery bonus");
    }

    // ------------------------------------------------------------------ sonuç ekranı

    int OrderTotal() => OrderManager.Instance != null && OrderManager.Instance.Recipe != null ? OrderManager.Instance.Recipe.TotalCount : 0;

    int OrderHave()
    {
        OrderManager o = OrderManager.Instance;
        if (o == null || o.Recipe == null) return 0;
        int have = 0;
        foreach (Recipe.Entry e in o.Recipe.ingredients)
            if (e != null && e.ingredient != null) have += Mathf.Min(o.Collected(e.ingredient), e.count);
        return have;
    }

    /// <summary>Kaybedilince eksik kalan teslim koşulları (skor ve/veya sipariş).</summary>
    string MissingGoals()
    {
        bool score = ScoreGoalMet, recipe = RecipeGoalMet;
        if (!Preset.requireRecipe) return score ? "Score goal met, but not served in time" : "Score goal not reached";
        if (score && recipe) return "Goals met, but the order wasn't served";
        if (!score && !recipe) return "Score goal and order not finished";
        return score ? "Order not finished" : "Score goal not reached";
    }

    public bool Describe(GameState state, out string title, out string subtitle, out string stats)
    {
        title = subtitle = stats = "";
        if (state == GameState.Won) OnDelivered();
        switch (state)
        {
            case GameState.Ready:
                title = "Temari Challenge";
                subtitle = $"{Preset.displayName}: reach {Preset.targetScore} points" +
                           (Preset.requireRecipe ? ", collect the order" : "") + " and serve it on the castle plate.";
                return true;
            case GameState.Won:
                title = "Challenge Cleared!";
                subtitle = $"{Preset.displayName} · Goal {Preset.targetScore} points" + (RareFound > 0 ? " · Rare treasure found!" : "");
                stats = $"<size=135%>Score  <b>{Score}</b></size>\n" +
                        $"Treasures {CollectiblesFound}/{CollectiblesTotal}   ·   Rare {RareFound}/{RareTotal}   ·   Types {TypesFound}/{TypesTotal}\n" +
                        $"<size=90%>Includes delivery bonus +{DeliveryBonus}</size>";
                return true;
            case GameState.Lost:
                bool timeUp = GameManager.Instance != null && GameManager.Instance.TimeLeft <= 0f;
                title = timeUp ? "Time's Up!" : "Out of Hearts";
                subtitle = $"{Preset.displayName} · {MissingGoals()}";
                stats = $"<size=135%>Score  <b>{Score}</b> / {Preset.targetScore}</size>\n" +
                        (Preset.requireRecipe ? $"Order {OrderHave()}/{OrderTotal()}" : $"Ingredients {OrderHave()}/{OrderTotal()}") +
                        $"   ·   Treasures {CollectiblesFound}/{CollectiblesTotal}   ·   Rare {RareFound}/{RareTotal}";
                return true;
        }
        return false;
    }
}
