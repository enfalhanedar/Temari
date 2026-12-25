using UnityEngine;

/// <summary>
/// Sipariş ve oyun akışının sesleri ve efektleri: malzeme toplama, tarif tamamlandı (tabak açıldı), servis,
/// kazanma, kaybetme ve sürenin son saniyelerinde tik sesi. Yalnızca OrderManager ve GameManager olaylarını
/// dinler. Sahnedeki Feedback objesine, FeedbackPlayer'ın yanına eklenir (Temari > Setup Feedback).
/// </summary>
public class GameFeedback : MonoBehaviour
{
    OrderManager order;
    GameManager game;
    Transform temari;
    Transform plate;
    int lastTickSecond = -1;

    static FeedbackSettings Settings => FeedbackPlayer.Instance != null ? FeedbackPlayer.Instance.Settings : null;

    void Start()
    {
        // OrderManager ve GameManager kendilerini Awake'te kaydeder; Start'ta hazırlar.
        order = OrderManager.Instance;
        game = GameManager.Instance;
        TemariController t = FindObjectOfType<TemariController>();
        if (t != null) temari = t.transform;
        ServingPlate p = FindObjectOfType<ServingPlate>();
        if (p != null) plate = p.transform;

        if (order != null)
        {
            order.IngredientCollected += OnCollected;
            order.IngredientRepeated += OnCollected;     // aynı malzemenin sonraki toplanışları (Challenge)
            order.OrderCompleted += OnCompleted;
            order.OrderDelivered += OnDelivered;
        }
        if (game != null) game.StateChanged += OnGameState;
    }

    void OnDestroy()
    {
        if (order != null)
        {
            order.IngredientCollected -= OnCollected;
            order.IngredientRepeated -= OnCollected;
            order.OrderCompleted -= OnCompleted;
            order.OrderDelivered -= OnDelivered;
        }
        if (game != null) game.StateChanged -= OnGameState;
    }

    void Update()
    {
        FeedbackSettings s = Settings;
        if (s == null || game == null || game.State != GameState.Playing) return;
        if (game.TimeLeft > s.timerWarningSeconds) { lastTickSecond = -1; return; }
        int second = Mathf.CeilToInt(game.TimeLeft);
        if (second == lastTickSecond || second <= 0) return;
        lastTickSecond = second;
        FeedbackPlayer.Play(s.timerTick, Listener);
    }

    Vector3 TemariPosition => temari != null ? temari.position : transform.position;
    Vector3 PlatePosition => plate != null ? plate.position : TemariPosition;
    static Vector3 Listener => Camera.main != null ? Camera.main.transform.position : Vector3.zero;

    // Malzeme Temari dokununca toplanır: parıltı ve ses topun olduğu yerde.
    void OnCollected(Ingredient ingredient) => Play(s => s.ingredientCollected, TemariPosition);
    void OnCompleted() => Play(s => s.orderCompleted, PlatePosition);
    void OnDelivered() => Play(s => s.delivered, PlatePosition);

    void OnGameState(GameState state)
    {
        if (state == GameState.Won) Play(s => s.won, Listener);
        else if (state == GameState.Lost) Play(s => s.lost, Listener);
    }

    static void Play(System.Func<FeedbackSettings, FeedbackCue> pick, Vector3 position)
    {
        FeedbackSettings s = Settings;
        if (s != null) FeedbackPlayer.Play(pick(s), position);
    }
}
