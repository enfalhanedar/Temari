using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Ready, Playing, Won, Lost }

/// <summary>
/// Oyun durumu: süre sayacý, kazanma/kaybetme, Start ve Retry.
/// Sahnede boþ bir objeye eklenir (her sahnede bir tane).
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] TemariHealth temariHealth;

    public GameState State { get; private set; }
    public float TimeLeft { get; private set; }

    /// <summary>Durum her deðiþtiðinde çaðrýlýr (UI ve ses için).</summary>
    public event Action<GameState> StateChanged;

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
        else Debug.LogError("GameManager: Temari Health alaný boþ.", this);

        SetState(GameState.Ready);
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
        else if (TemariInput.ConfirmPressed)
        {
            if (State == GameState.Ready) SetState(GameState.Playing);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    void OnDelivered()
    {
        if (State == GameState.Playing) SetState(GameState.Won);
    }

    void OnDied()
    {
        if (State == GameState.Playing) SetState(GameState.Lost);
    }

    void SetState(GameState newState)
    {
        State = newState;
        // Oynanmýyorken oyun donar; top ve süre durur.
        Time.timeScale = newState == GameState.Playing ? 1f : 0f;
        StateChanged?.Invoke(newState);
    }
}