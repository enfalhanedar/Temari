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
    /// <summary>Puan tablosundaki malzemelerden toplanan pickup sayısı (tekrarlar dahil) ve farklı tür sayısı.</summary>
    public int IngredientPickupsCollected { get; private set; }
    public int IngredientTypesCollected => gatheredIngredients.Count;
    public int IngredientTypesTotal => settings.ingredientScores != null ? settings.ingredientScores.ingredients.Length : 0;
    readonly HashSet<Ingredient> gatheredIngredients = new HashSet<Ingredient>();
    public bool ScoreGoalMet => Preset == null || Score >= Preset.targetScore;
    public bool RecipeGoalMet => Preset == null || !Preset.requireRecipe || (OrderManager.Instance != null && OrderManager.Instance.RecipeCollected);
    public int DeliveryBonus { get; private set; }

    // Skor dökümü (sonuç ekranı). Yalnız gerçekten eklenen puanlar sayılır; toplamları Score'a eşittir. Hesap ChallengeScoring'de.
    /// <summary>Toplanabilirlerden (ilk bulma bonusu dahil).</summary>
    public int TreasurePoints { get; private set; }
    /// <summary>Sipariş malzemelerinden (ileride topping puanları da buraya ya da ayrı bir kalemine eklenir).</summary>
    public int IngredientPoints { get; private set; }
    /// <summary>Tam set bonusu.</summary>
    public int FullSetPoints { get; private set; }
    /// <summary>Teslim bonusunun süre ve kalp kısımları.</summary>
    public int DeliveryTimePoints { get; private set; }
    public int DeliveryHeartPoints { get; private set; }

    /// <summary>Bu zorlukta oturum başındaki en iyi skor (yoksa HasPersonalBest false). Rekor yalnız temizlenen oturumdan gelir.</summary>
    public bool HasPersonalBest { get; private set; }
    public int PersonalBest { get; private set; }
    /// <summary>Bu oturum yeni rekor kırdı mı (yalnız Won).</summary>
    public bool IsNewRecord { get; private set; }
    bool recordSubmitted;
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
        HasPersonalBest = ChallengeRecords.TryGetBest(Difficulty, out int best);
        PersonalBest = best;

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
        // Akıllı küresel topping'ler (prototip): Temari'ye oyun başında eklenir; sahne değişmez.
        if (settings.toppingLayout != null)
        {
            TemariController temari = FindObjectOfType<TemariController>();
            // R1 kompozisyonları (Aşama 3, deneysel): toppingLayout.r1 atanınca prototip yerine R1 bileşeni kurulur.
            if (temari != null && settings.toppingLayout.r1 != null)
            {
                if (!temari.TryGetComponent(out ChallengeR1Toppings _))
                    temari.gameObject.AddComponent<ChallengeR1Toppings>().Bind(settings.toppingLayout.r1);
            }
            else if (temari != null && !temari.TryGetComponent(out ChallengeTemariToppings _))
                temari.gameObject.AddComponent<ChallengeTemariToppings>().Bind(settings.toppingLayout);
        }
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
            // Topping sistemi ya da malzeme puan tablosu açıkken tekrar toplanan malzeme de alınır ve puan verir (görüntü değişmez).
            order.AcceptRepeats = settings.toppingLayout != null || settings.ingredientScores != null;
            // Puan tablosundaki malzemeler tariften bağımsız toplanır (ilk toplama topping'i gösterir).
            if (settings.ingredientScores != null) order.OutsideRecipeFilter = settings.ingredientScores.Contains;
            order.IngredientRepeated += OnIngredient;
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
            order.IngredientRepeated -= OnIngredient;
            order.AcceptRepeats = false;
            order.OutsideRecipeFilter = null;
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
        if (AddScore(points, label)) TreasurePoints += points;
        CollectibleCollected?.Invoke(c, points, firstOfType);

        if (d.grantedEffect != null && GameplayEffectController.Player != null)
            GameplayEffectController.Player.Apply(d.grantedEffect, d);

        if (!FullSetAwarded && allTypes.Count > 1 && foundTypes.Count >= allTypes.Count)
        {
            FullSetAwarded = true;
            int bonus = ChallengeScoring.FullSet(settings.fullSetBonus, Preset.scoreMultiplier);
            if (AddScore(bonus, "Full set!")) FullSetPoints += bonus;
            FullSetCompleted?.Invoke();
        }
    }

    /// <summary>Etkin oynanış efektlerinin skor çarpanı (efekt yoksa 1). Teslim bonusuna uygulanmaz.</summary>
    static float EffectScoreMultiplier =>
        GameplayEffectController.Player != null ? GameplayEffectController.Player.GetStat(EffectStat.ScoreMultiplier) : 1f;

    void OnIngredient(Ingredient ingredient)
    {
        int points = ChallengeScoring.Ingredient(IngredientBaseScore(ingredient), Preset.scoreMultiplier, EffectScoreMultiplier);
        if (ingredient != null && settings.ingredientScores != null && settings.ingredientScores.Contains(ingredient))
        {
            IngredientPickupsCollected++;
            gatheredIngredients.Add(ingredient);
        }
        // ScoreChanged dinleyicileri (HUD bildirimi) puanın hangi malzemeden geldiğini buradan okur.
        ScoringIngredient = ingredient;
        try { if (AddScore(points, ingredient != null ? ingredient.displayName : "Ingredient")) IngredientPoints += points; }
        finally { ScoringIngredient = null; }
    }

    /// <summary>Yalnız malzeme puanı eklenirken (ScoreChanged sırasında) dolu: puanı getiren malzeme. Diğer puanlarda null.</summary>
    public Ingredient ScoringIngredient { get; private set; }

    /// <summary>Malzemenin temel puanı: puan tablosunda varsa nadirliğinden, yoksa ingredientScore (eski kural).</summary>
    public int IngredientBaseScore(Ingredient ingredient) =>
        settings.ingredientScores != null && settings.ingredientScores.TryGet(ingredient, out _, out int score) ? score : settings.ingredientScore;

    /// <summary>Puanı ekler; eklendiyse true (0 puan ya da oyun bitmişse false).</summary>
    bool AddScore(int points, string label)
    {
        if (points == 0) return false;
        GameManager game = GameManager.Instance;
        if (game != null && game.State != GameState.Playing) return false;      // sonuçtan sonra skor değişmez
        Score += points;
        ScoreChanged?.Invoke(Score, points, label);
        if (!scoreGoalAnnounced && Preset.targetScore > 0 && ScoreGoalMet)
        {
            scoreGoalAnnounced = true;
            ScoreGoalReached?.Invoke();
        }
        OrderManager order = OrderManager.Instance;
        if (order == null) return true;
        // Tarif gerekmeyen preset: skor hedefi tek başına tabağı açar.
        if (!Preset.requireRecipe && ScoreGoalMet) order.CompleteForTesting();
        else order.Reevaluate();
        return true;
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
        DeliveryTimePoints = time;
        DeliveryHeartPoints = hearts;
        DeliveryBonus = time + hearts;
        Score += DeliveryBonus;
        ScoreChanged?.Invoke(Score, DeliveryBonus, "Delivery bonus");
    }

    // ------------------------------------------------------------------ sonuç ekranı

    /// <summary>Sonuç ekranının Reverie skin'i (öğretici içeriğinden). Boşsa sonuç ekranı eski metin dökümünü kullanır.</summary>
    public UiSkin ResultSkin => settings.tutorial != null ? settings.tutorial.skin : null;
    /// <summary>Sipariş malzemelerinden toplanan / toplam (sonuç sayaçları).</summary>
    public int IngredientsCollected => OrderHave();
    public int IngredientsTotal => OrderTotal();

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
        string short_ = $"{Mathf.Max(0, Preset.targetScore - Score)} points short of the goal";
        if (!Preset.requireRecipe) return score ? "The plate was open, but not served in time" : short_;
        if (score && recipe) return "Goals met, but the order wasn't served";
        if (!score && !recipe) return short_ + ", order not finished";
        return score ? "Order not finished" : short_;
    }

    /// <summary>Skor dökümü satırı: sıfır olmayan kalemler (toplanabilirler her zaman).</summary>
    string Breakdown(bool withDelivery)
    {
        // Toplama ve servis bonusları ayrı satırda: dört parça tek satırda kartın dışına taşıyor.
        var sb = new System.Text.StringBuilder();
        int lineStart = 0;
        void Part(string name, int points, bool always = false)
        {
            if (points == 0 && !always) return;
            if (sb.Length > lineStart) sb.Append("   ·   ");
            sb.Append(name).Append(" +").Append(points);
        }
        Part("Kin-Temari", TreasurePoints);
        Part("Ingredients", IngredientPoints);
        Part("Full set", FullSetPoints);
        if (withDelivery && (DeliveryTimePoints != 0 || DeliveryHeartPoints != 0))
        {
            sb.Append('\n');
            lineStart = sb.Length;
            Part("Time", DeliveryTimePoints);
            Part("Hearts", DeliveryHeartPoints);
        }
        return sb.ToString();
    }

    /// <summary>Temizlenen oturumu rekor olarak bildirir (bir kez).</summary>
    void SubmitRecord()
    {
        if (recordSubmitted) return;
        recordSubmitted = true;
        IsNewRecord = ChallengeRecords.SubmitCleared(Difficulty, Score, out _);
    }

    string RecordColor => settings.tutorial != null && settings.tutorial.skin != null
        ? "#" + ColorUtility.ToHtmlStringRGB(settings.tutorial.skin.vermilion) : null;

    /// <summary>Kişisel rekor satırı (Won: yeni rekor ya da en iyi; Lost: kayıtlı en iyi, yoksa boş).</summary>
    string BestLine(bool won)
    {
        string name = Preset.displayName;
        if (won && IsNewRecord)
        {
            string mark = RecordColor != null ? $"<color={RecordColor}><b>NEW RECORD!</b></color>" : "<b>NEW RECORD!</b>";
            return HasPersonalBest ? $"{mark}   <size=90%>Previous best {PersonalBest}</size>" : $"{mark}   <size=90%>First clear on {name}</size>";
        }
        if (!HasPersonalBest) return won ? "" : $"<size=90%>No {name} clear yet</size>";
        return $"<size=90%>Best on {name}  {PersonalBest}</size>";
    }

    public bool Describe(GameState state, out string title, out string subtitle, out string stats)
    {
        title = subtitle = stats = "";
        if (state == GameState.Won) { OnDelivered(); SubmitRecord(); }
        switch (state)
        {
            case GameState.Ready:
                title = "Temari Challenge";
                subtitle = $"{Preset.displayName}: reach {Preset.targetScore} points" +
                           (Preset.requireRecipe ? ", collect the order" : "") + " and serve it on the castle plate.";
                return true;
            case GameState.Won:
                title = "Challenge Cleared!";
                // Görsel özet (ChallengeResultsPanel) skor, rekor, döküm ve sayaçları gösterir; metin yalnız başlık ve alt yazı.
                if (ResultSkin != null) { subtitle = Preset.displayName + (RareFound > 0 ? " · Kin-Temari found!" : ""); return true; }
                subtitle = $"{Preset.displayName} · Goal {Preset.targetScore} points" + (RareFound > 0 ? " · Kin-Temari found!" : "");
                string best = BestLine(true);
                stats = $"<size=135%>Score  <b>{Score}</b></size>\n" +
                        (best.Length > 0 ? best + "\n" : "") +
                        $"<size=90%>{Breakdown(true)}</size>\n" +
                        $"<size=90%>Ingredient types {IngredientTypesCollected}/{IngredientTypesTotal}   ·   Ingredients {IngredientPickupsCollected}</size>";
                return true;
            case GameState.Lost:
                bool timeUp = GameManager.Instance != null && GameManager.Instance.TimeLeft <= 0f;
                title = timeUp ? "Time's Up!" : "Out of Hearts";
                subtitle = $"{Preset.displayName} · {MissingGoals()}";
                if (ResultSkin != null) return true;
                stats = $"<size=135%>Score  <b>{Score}</b> / {Preset.targetScore}</size>\n" +
                        $"<size=90%>{Breakdown(false)}</size>\n" +
                        "<size=90%>" + (Preset.requireRecipe ? $"Order {OrderHave()}/{OrderTotal()}   ·   " : "") +
                        $"Ingredient types {IngredientTypesCollected}/{IngredientTypesTotal}   ·   Ingredients {IngredientPickupsCollected}</size>\n" +
                        BestLine(false);
                return true;
        }
        return false;
    }
}
