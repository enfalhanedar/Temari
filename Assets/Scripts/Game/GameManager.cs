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
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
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
                SceneManager.LoadScene(NextLevelName);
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

    void ReloadLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void LoadFirstLevel()
    {
        string first = levelList != null ? levelList.First : null;
        if (first != null && Application.CanStreamedLevelBeLoaded(first)) SceneManager.LoadScene(first);
        else ReloadLevel();
    }

    void SetState(GameState newState)
    {
        State = newState;
        // Oynanmıyorken oyun donar; top ve süre durur.
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;
        StateChanged?.Invoke(newState);
    }
}
