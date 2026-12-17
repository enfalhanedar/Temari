using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Ready, Playing, Won, Lost }

/// <summary>Kazanınca ne olacağı.</summary>
public enum LevelOutcome { None, NextLevel, NextLevelNotReady, DemoCompleted }

/// <summary>
/// Oyun durumu: süre sayacı, kazanma/kaybetme, Start, Retry ve level geçişi.
/// Sahnede boş bir objeye eklenir (her sahnede bir tane).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] TemariHealth temariHealth;
    [Tooltip("İşaretliyse sahne açılınca oyun hemen başlar. Kapalıysa Enter beklenir (Ready ekranı).")]
    [SerializeField] bool startImmediately = true;
    [Tooltip("Level sırası. Boşsa kazanınca Demo Completed ekranı çıkar.")]
    [SerializeField] LevelList levelList;

    public GameState State { get; private set; }
    public float TimeLeft { get; private set; }
    /// <summary>Kazanınca belirlenir: sıradaki level'e mi geçilecek, yoksa demo mu bitti.</summary>
    public LevelOutcome Outcome { get; private set; }
    /// <summary>Sıradaki level'in sahne adı (yoksa null).</summary>
    public string NextLevelName { get; private set; }

    /// <summary>Durum her değiştiğinde çağrılır (UI ve ses için).</summary>
    public event Action<GameState> StateChanged;

    /// <summary>Oyun duraklatıldı mı (Esc)? Yalnızca Playing sırasında olabilir; durum değişmez, oyun donar.</summary>
    public bool IsPaused { get; private set; }
    /// <summary>Duraklatılınca ya da devam edilince çağrılır (pause menüsü için).</summary>
    public event Action<bool> PauseChanged;
    /// <summary>Kazanınca sıradaki level'e geçişe kalan süre (s); sonuç ekranı geri sayım için okur.</summary>
    public float NextLevelCountdown => levelList != null ? Mathf.Max(0f, levelList.nextLevelDelay - wonTimer) : 0f;
    /// <summary>Ana menü sahnesi Build Settings'te var mı?</summary>
    public bool HasMainMenu => SceneFader.CanLoad(MainMenuScene);

    /// <summary>Pause ve sonuç ekranının döndüğü menü: SetMainMenuScene ile verildiyse o, yoksa Level List'teki.</summary>
    public string MainMenuScene => !string.IsNullOrEmpty(mainMenuOverride) ? mainMenuOverride : levelList != null ? levelList.mainMenuScene : null;

    /// <summary>
    /// Bu oturumda dönülecek ana menüyü değiştirir (ör. Challenge, tam oyunun menüsünden açıldıysa MainMenu'ye döner).
    /// Çağrılmazsa davranış aynıdır.
    /// </summary>
    public void SetMainMenuScene(string scene) => mainMenuOverride = scene;

    string mainMenuOverride;

    /// <summary>Açıkken süre akmaz ve süre bitimiyle kaybedilmez. Varsayılan kapalı; yalnız test modları açar.</summary>
    public bool TimerPaused { get; set; }

    /// <summary>Kalan süreyi değiştirir (Challenge Mode zorluk preset'leri). Çağrılmazsa süre tariften gelir.</summary>
    public void SetTimeLeft(float seconds) => TimeLeft = Mathf.Max(0f, seconds);

    float wonTimer;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        OrderManager order = OrderManager.Instance;
        if (order != null)
        {
            if (order.Recipe != null) TimeLeft = order.Recipe.timeLimit;
            order.OrderDelivered += OnDelivered;
        }
        if (temariHealth != null) temariHealth.Died += OnDied;
        else Debug.LogError("GameManager: Temari Health alanı boş.", this);

        SetState(startImmediately ? GameState.Playing : GameState.Ready);
    }

    void OnDestroy()
    {
        if (OrderManager.Instance != null) OrderManager.Instance.OrderDelivered -= OnDelivered;
        if (temariHealth != null) temariHealth.Died -= OnDied;
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (State == GameState.Playing && TemariInput.PausePressed) SetPaused(!IsPaused);
        if (IsPaused) return;

        if (State == GameState.Playing)
        {
            if (TimerPaused) return;
            TimeLeft -= Time.deltaTime;
            if (TimeLeft <= 0f)
            {
                TimeLeft = 0f;
                SetState(GameState.Lost);
            }
        }
        else if (State == GameState.Won && Outcome == LevelOutcome.NextLevel)
        {
            // Oyun donuk olduğu için ölçeksiz zaman sayılır. Enter beklemeyi kısaltır.
            wonTimer += Time.unscaledDeltaTime;
            if (wonTimer >= levelList.nextLevelDelay || TemariInput.ConfirmPressed)
                LoadNextLevel();
        }
        else if (TemariInput.ConfirmPressed)
        {
            if (State == GameState.Ready) SetState(GameState.Playing);
            else if (State == GameState.Won && Outcome == LevelOutcome.DemoCompleted) LoadFirstLevel();
            else ReloadLevel();
        }
    }

    void OnDelivered()
    {
        if (State != GameState.Playing) return;
        DecideOutcome();
        SetState(GameState.Won);
    }

    void OnDied()
    {
        if (State == GameState.Playing) SetState(GameState.Lost);
    }

    /// <summary>Kazanınca sıradaki level'e mi geçileceğine, demo mu bittiğine karar verir.</summary>
    void DecideOutcome()
    {
        wonTimer = 0f;
        string current = SceneManager.GetActiveScene().name;
        if (levelList != null && !levelList.Contains(current))
            Debug.LogWarning($"GameManager: '{current}' sahnesi Level List'te yok; demo bitti sayılıyor.", this);

        NextLevelName = levelList != null ? levelList.NextAfter(current) : null;
        if (NextLevelName == null) Outcome = LevelOutcome.DemoCompleted;
        else if (Application.CanStreamedLevelBeLoaded(NextLevelName)) Outcome = LevelOutcome.NextLevel;
        else Outcome = LevelOutcome.NextLevelNotReady;
    }

    // ------------------------------------------------------------------ menülerin çağırdığı eylemler

    /// <summary>Oyunu duraklatır ya da devam ettirir (pause menüsü). Yalnızca oynanırken duraklatılabilir.</summary>
    public void SetPaused(bool paused)
    {
        if (State != GameState.Playing) paused = false;
        if (IsPaused == paused) return;
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        AudioListener.pause = paused;
        PauseChanged?.Invoke(paused);
    }

    /// <summary>Ready ekranından oyunu başlatır.</summary>
    public void StartLevel()
    {
        if (State == GameState.Ready) SetState(GameState.Playing);
    }

    /// <summary>Bu level'i baştan oynat (Retry).</summary>
    public void ReloadLevel()
    {
        Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // Build Settings'te olmayan sahne (SE417 arenası, editörde test): yolundan yeniden yüklenir.
        if (scene.buildIndex < 0) { SceneFader.LoadEditorScene(scene.path); return; }
#endif
        SceneFader.Load(scene.buildIndex);
    }

    /// <summary>Sıradaki level'e geç; yoksa bu level'i yeniden yükle.</summary>
    public void LoadNextLevel()
    {
        if (!string.IsNullOrEmpty(NextLevelName) && Application.CanStreamedLevelBeLoaded(NextLevelName)) SceneFader.Load(NextLevelName);
        else ReloadLevel();
    }

    /// <summary>İlk level'den başla (demo bitince).</summary>
    public void LoadFirstLevel()
    {
        string first = levelList != null ? levelList.First : null;
        if (first != null && Application.CanStreamedLevelBeLoaded(first)) SceneFader.Load(first);
        else ReloadLevel();
    }

    /// <summary>Ana menüye dön (sahne yoksa hiçbir şey yapmaz).</summary>
    public void LoadMainMenu()
    {
        if (HasMainMenu) SceneFader.LoadAnywhere(MainMenuScene);
    }

    void SetState(GameState newState)
    {
        if (newState != GameState.Playing && IsPaused)
        {
            IsPaused = false;
            AudioListener.pause = false;
            PauseChanged?.Invoke(false);
        }
        State = newState;
        // Oynanmıyorken oyun donar; top ve süre durur.
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;
        StateChanged?.Invoke(newState);
    }
}
