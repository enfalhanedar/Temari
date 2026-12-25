using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Challenge ↔ öğretici köprüsü. ChallengeManager, ChallengeSettings.tutorial atanmışsa ekler.
/// Oyun olaylarını TutorialDirector eylem anahtarlarına çevirir, yakınlık hedeflerini ve hedef kartı metnini verir.
/// Pause menüsüne Controls ekranını kurar. Paylaşılan bileşenlerin davranışı değişmez (yalnız olay dinler).
///
/// Eylem/olay anahtarları: move, look (yönetici ölçer), jump, airJump, boost, dash, airDash, collect, ingredient,
/// mochiBounce, scoreGoal, goalsMet, delivered, river. Yakınlık: treasure, ingredient, mochi, wasabi, plate.
/// İleride: poison, cleanse, special (TutorialHintZone ya da efekt çerçevesinden Notify).
/// </summary>
public class ChallengeTutorial : MonoBehaviour
{
    ChallengeManager challenge;
    TutorialDirector director;
    TemariController player;
    OrderManager order;
    TemariRiverStain stain;
    readonly HashSet<MochiBounce> mochis = new HashSet<MochiBounce>();
    float mochiScan;

    public void Bind(ChallengeManager manager, TutorialContent content, UiTheme theme)
    {
        challenge = manager;
        player = FindObjectOfType<TemariController>();
        order = OrderManager.Instance != null ? OrderManager.Instance : FindObjectOfType<OrderManager>();

        var go = new GameObject("Tutorial");
        go.transform.SetParent(transform, false);
        director = go.AddComponent<TutorialDirector>();
        director.Bind(content, player != null ? player.transform : null, theme);
        director.Objective = ObjectiveText;
        director.FillTokens = Fill;
        director.RequirementMet = key => key == "score" ? challenge.ScoreGoalMet : key == "order" ? challenge.RecipeGoalMet : key == "plate" && order != null && order.IsComplete;

        director.RegisterTargets("treasure", () => FindObjectsOfType<ChallengeCollectible>().Cast<Component>());
        director.RegisterTargets("ingredient", () => FindObjectsOfType<IngredientPickup>().Cast<Component>());
        director.RegisterTargets("mochi", () => FindObjectsOfType<MochiBounce>().Cast<Component>());
        director.RegisterTargets("wasabi", () => FindObjectsOfType<WasabiBrain>().Cast<Component>());
        director.RegisterTargets("plate", () => FindObjectsOfType<ServingPlate>().Cast<Component>());

        if (player != null)
        {
            player.Jumped += OnJumped;
            player.AirJumped += OnAirJumped;
            player.BoostStarted += OnBoost;
            player.Dashed += OnDashed;
            player.AirDashed += OnAirDashed;
        }
        ChallengeCollectible.Collected += OnCollected;
        challenge.ScoreGoalReached += OnScoreGoal;
        challenge.GoalsMet += OnGoalsMet;
        if (order != null)
        {
            order.IngredientCollected += OnIngredient;
            order.OrderDelivered += OnDelivered;
        }

        ControlsReferencePanel.Install(FindObjectOfType<PauseMenuView>(true), content, theme);
        if (content.skin != null) StartCoroutine(Restyle(content.skin, theme));
    }

    /// <summary>Sakura Reverie: öğretici kartları, sipariş fişi, pause, ayarlar, Controls ve sonuç kartları washi kâğıdına geçer (yalnız Challenge).</summary>
    System.Collections.IEnumerator Restyle(UiSkin skin, UiTheme theme)
    {
        yield return null;
        // Arenadaki tüm ekran canvas'ları (öğretici, HUD, menüler); sahne geçiş perdesi hariç.
        foreach (Canvas canvas in FindObjectsOfType<Canvas>(true))
        {
            if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace || canvas.GetComponent<SceneFader>() != null) continue;
            ReverieRestyle.Apply(canvas.transform, theme, skin);
            ReverieContrast.Attach(canvas.gameObject, 0.82f);
        }
    }

    void OnDestroy()
    {
        if (player != null)
        {
            player.Jumped -= OnJumped;
            player.AirJumped -= OnAirJumped;
            player.BoostStarted -= OnBoost;
            player.Dashed -= OnDashed;
            player.AirDashed -= OnAirDashed;
        }
        ChallengeCollectible.Collected -= OnCollected;
        if (challenge != null) { challenge.ScoreGoalReached -= OnScoreGoal; challenge.GoalsMet -= OnGoalsMet; }
        if (order != null) { order.IngredientCollected -= OnIngredient; order.OrderDelivered -= OnDelivered; }
        foreach (MochiBounce m in mochis) if (m != null) m.Bounced -= OnMochi;
        if (stain != null) stain.RiverEntered -= OnRiver;
    }

    void Update()
    {
        // Sonradan eklenen bileşenler: nehir boyası ArenaPlayer.Start'ta, mochi'ler sahnede.
        if (stain == null && player != null && player.TryGetComponent(out stain)) stain.RiverEntered += OnRiver;
        mochiScan -= Time.unscaledDeltaTime;
        if (mochiScan <= 0f)
        {
            mochiScan = 3f;
            foreach (MochiBounce m in FindObjectsOfType<MochiBounce>())
                if (mochis.Add(m)) m.Bounced += OnMochi;
        }
    }

    // Çift zıplama da Jumped yayınlar; yerden zıplamayı ayırmak için havada olanı ayrıca bildiririz.
    void OnJumped() => TutorialDirector.Notify("jump");
    void OnAirJumped() => TutorialDirector.Notify("airJump");
    void OnBoost() => TutorialDirector.Notify("boost");
    void OnDashed() => TutorialDirector.Notify("dash");
    void OnAirDashed() => TutorialDirector.Notify("airDash");
    void OnCollected(ChallengeCollectible c) => TutorialDirector.Notify("collect");
    void OnIngredient(Ingredient i) => TutorialDirector.Notify("ingredient");
    void OnMochi(float speed) => TutorialDirector.Notify("mochiBounce");
    void OnScoreGoal() => TutorialDirector.Notify("scoreGoal");
    void OnGoalsMet() => TutorialDirector.Notify("goalsMet");
    void OnDelivered() => TutorialDirector.Notify("delivered");
    void OnRiver() => TutorialDirector.Notify("river");

    /// <summary>Hedef kartı: aşamaya göre içerikteki metin; {score}, {target}, {left}, {order} doldurulur.</summary>
    string ObjectiveText()
    {
        TutorialContent c = director.Content;
        if (challenge == null || challenge.Preset == null) return null;
        if (IngredientTicketView.Replaces(challenge)) return null;      // sol üstte malzeme fişi var; teslim yazısı da orada
        bool scoreMet = challenge.ScoreGoalMet, recipeMet = challenge.RecipeGoalMet;
        string key = scoreMet && recipeMet ? "deliver" : scoreMet ? "order" : recipeMet ? "score" : "gather";
        string text = c.Objective(key) ?? c.Objective("gather");
        if (text == null) return null;
        return Fill(text);
    }

    /// <summary>{score}, {target}, {left}, {order} anahtarlarını güncel değerlerle doldurur.</summary>
    string Fill(string text)
    {
        if (text == null || challenge == null || challenge.Preset == null) return text;
        int target = challenge.Preset.targetScore;
        int orderLeft = 0;
        if (order != null && order.Recipe != null)
            foreach (Recipe.Entry e in order.Recipe.ingredients)
                if (e != null && e.ingredient != null) orderLeft += Mathf.Max(0, e.count - order.Collected(e.ingredient));
        int total = order != null && order.Recipe != null ? order.Recipe.TotalCount : 0;
        bool plateOpen = order != null && order.IsComplete;
        text = text.Replace("{have}", (total - orderLeft).ToString()).Replace("{total}", total.ToString())
                   .Replace("{plate}", plateOpen ? "open, roll onto it!" : "closed");
        return text.Replace("{score}", challenge.Score.ToString())
                   .Replace("{target}", target.ToString())
                   .Replace("{left}", Mathf.Max(0, target - challenge.Score).ToString())
                   .Replace("{order}", orderLeft.ToString());
    }
}
