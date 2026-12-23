using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GEÇİCİ (M3'te kaldırılır): playtest kaydı. Her level denemesini bir metin dosyasına yazar; sahneye
/// eklenmesi gerekmez, GameManager olan her sahnede kendiliğinden başlar.
/// Kaydedilenler: toplama sırası ve zamanları, tarifin tamamlanması, düşmeler, Wasabi ve chopstick çarpmaları,
/// pirinç atışları ve isabetleri, pause, zeminde (güverte dışında) geçen süre, en yüksek hız, konum izi ve sonuç.
/// Dosya: Application.persistentDataPath/Playtests/playtest_tarih.txt (oyun açık kaldıkça bütün denemeler
/// aynı dosyaya eklenir). Konsola da yolu yazılır. Yalnızca olayları dinler; oyuna dokunmaz.
/// Yalnız editörde ve development build'de başlar (release build'de kapalı).
/// </summary>
public class PlaytestDebugLogger : MonoBehaviour
{
    const float TrailInterval = 5f;          // konum izi aralığı (s)
    const float GroundHeight = 0.6f;         // bu yüksekliğin altı "zemin" (güvertelerin dışı) sayılır

    static string filePath;
    static int attempt;

    readonly StringBuilder events = new StringBuilder();
    readonly List<string> collected = new List<string>();
    GameManager game;
    OrderManager order;
    TemariController temari;
    TemariHealth health;
    TemariRiceThrower thrower;
    float timeLimit;
    int falls, wasabiHits, chopstickHits, riceThrows, aimedThrows, riceHits, pauses, lastHearts;
    float maxSpeed, groundTime, trailTimer, strongestLaunch;
    bool finished;

    // ------------------------------------------------------------------ kendiliğinden başlama

    // Yalnız editörde ve development build'de çalışır; release build'de hiç başlamaz, dosya yazmaz.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        SceneManager.sceneLoaded += (scene, mode) => Spawn();
        Spawn();
#endif
    }

    static void Spawn()
    {
        if (FindObjectOfType<GameManager>() == null || FindObjectOfType<PlaytestDebugLogger>() != null) return;
        new GameObject("PlaytestDebugLogger").AddComponent<PlaytestDebugLogger>();
    }

    // ------------------------------------------------------------------ olaylar

    void Start()
    {
        game = GameManager.Instance;
        order = OrderManager.Instance;
        temari = FindObjectOfType<TemariController>();
        health = temari != null ? temari.GetComponent<TemariHealth>() : null;
        thrower = temari != null ? temari.GetComponent<TemariRiceThrower>() : null;
        if (game == null || temari == null) { Destroy(gameObject); return; }

        timeLimit = order != null && order.Recipe != null ? order.Recipe.timeLimit : game.TimeLeft;
        lastHearts = health != null ? health.Hearts : 0;
        attempt++;

        if (order != null) { order.IngredientCollected += OnCollected; order.OrderCompleted += OnCompleted; }
        game.StateChanged += OnStateChanged;
        game.PauseChanged += OnPause;
        if (health != null) { health.HeartsChanged += OnHearts; health.Respawned += OnRespawn; }
        if (thrower != null) thrower.RiceThrown += OnRiceThrown;
        RiceProjectile.Hit += OnRiceHit;
        foreach (WasabiHazard w in FindObjectsOfType<WasabiHazard>()) w.TemariHit += () => { wasabiHits++; Log("Wasabi çarptı"); };
        foreach (FleeingShrimp s in FindObjectsOfType<FleeingShrimp>()) s.Glued += () => Log("Karides pirince yapıştı");
        foreach (SpinningChopsticks c in FindObjectsOfType<SpinningChopsticks>())
        {
            string name = c.name;
            c.TemariLaunched += extra =>
            {
                chopstickHits++;
                strongestLaunch = Mathf.Max(strongestLaunch, extra);
                Log(Inv($"{name} savurdu (+{extra:0.0} m/s)"));
            };
        }
        Log(Inv($"Başladı: {SceneManager.GetActiveScene().name}, süre {timeLimit:0} sn"));
    }

    void OnDestroy()
    {
        RiceProjectile.Hit -= OnRiceHit;
        if (!finished && game != null && events.Length > 0) Finish("yarıda bırakıldı (sahne değişti)");
    }

    void Update()
    {
        if (finished || game == null || game.State != GameState.Playing || game.IsPaused) return;
        float dt = Time.deltaTime;
        maxSpeed = Mathf.Max(maxSpeed, temari.Speed);
        if (temari.transform.position.y < GroundHeight) groundTime += dt;
        trailTimer += dt;
        if (trailTimer >= TrailInterval)
        {
            trailTimer = 0f;
            Vector3 p = temari.transform.position;
            Log(Inv($"konum ({p.x:0}, {p.y:0.0}, {p.z:0}), hız {temari.Speed:0.0} m/s"));
        }
    }

    void OnCollected(Ingredient ingredient)
    {
        collected.Add(Inv($"{ingredient.displayName} ({Elapsed:0.0} sn)"));
        Log(Inv($"Toplandı: {ingredient.displayName}"));
    }

    void OnCompleted() => Log("Tarif tamamlandı, tabak açıldı");
    void OnRespawn() { falls++; Log("Düştü, başa döndü"); }
    void OnRiceThrown() { riceThrows++; if (thrower.LastThrowAimed) aimedThrows++; }
    void OnRiceHit(Vector3 point, bool hitTarget) { if (hitTarget) { riceHits++; Log("Pirinç isabet etti"); } }

    void OnPause(bool paused)
    {
        if (!paused) return;
        pauses++;
        Log("Pause");
    }

    void OnHearts(int hearts)
    {
        if (hearts < lastHearts) Log(Inv($"Kalp gitti: {hearts} kaldı"));
        lastHearts = hearts;
    }

    void OnStateChanged(GameState state)
    {
        if (state == GameState.Won) Finish(Inv($"KAZANDI, kalan süre {game.TimeLeft:0.0} sn"));
        else if (state == GameState.Lost) Finish(game.TimeLeft <= 0f ? "KAYBETTİ: süre bitti" : "KAYBETTİ: kalpler bitti");
    }

    // ------------------------------------------------------------------ yazma

    /// <summary>Sayılar sistem diline bakmadan noktalı yazılır (3.5, 3,5 değil): konumlar karışmasın.</summary>
    static string Inv(FormattableString s) => FormattableString.Invariant(s);

    float Elapsed => game != null ? timeLimit - game.TimeLeft : 0f;

    void Log(string message) => events.AppendLine(Inv($"  [{Elapsed,5:0.0} sn] {message}"));

    void Finish(string result)
    {
        if (finished) return;
        finished = true;
        Log(result);
        float elapsed = Mathf.Max(0.01f, Elapsed);
        var sb = new StringBuilder();
        sb.AppendLine(Inv($"=== Deneme {attempt} — {DateTime.Now:HH:mm:ss} — {SceneManager.GetActiveScene().name} ==="));
        sb.AppendLine(Inv($"Sonuç: {result}"));
        sb.AppendLine(Inv($"Süre: {elapsed:0.0} / {timeLimit:0} sn"));
        sb.AppendLine(Inv($"Toplama sırası: {(collected.Count > 0 ? string.Join(" → ", collected) : "-")}"));
        sb.AppendLine(Inv($"Kalan kalp: {(health != null ? health.Hearts : 0)}  |  Düşme: {falls}  |  Wasabi çarpması: {wasabiHits}"));
        sb.AppendLine(Inv($"Chopstick savurması: {chopstickHits} (en güçlü +{strongestLaunch:0.0} m/s)"));
        sb.AppendLine(Inv($"Pirinç: {riceThrows} atış ({aimedThrows} nişanlı), {riceHits} isabet  |  Pause: {pauses}"));
        sb.AppendLine(Inv($"Zeminde geçen süre: {groundTime:0} sn (%{groundTime / elapsed * 100f:0})  |  En yüksek hız: {maxSpeed:0.0} m/s"));
        sb.AppendLine("Olaylar:");
        sb.Append(events);
        sb.AppendLine();
        Write(sb.ToString());
    }

    static void Write(string text)
    {
        try
        {
            if (filePath == null)
            {
                string folder = Path.Combine(Application.persistentDataPath, "Playtests");
                Directory.CreateDirectory(folder);
                filePath = Path.Combine(folder, $"playtest_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
                Debug.Log("Playtest kaydı: " + filePath);
            }
            File.AppendAllText(filePath, text, Encoding.UTF8);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Playtest kaydı yazılamadı: " + e.Message);
        }
    }
}
