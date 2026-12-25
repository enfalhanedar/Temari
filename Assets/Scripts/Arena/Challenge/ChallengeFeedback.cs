using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Challenge olaylarını dinleyip ChallengeFeedbackSettings cue'larını FeedbackPlayer ile çalar. Oyun kodu ses bilmez.
/// ChallengeManager, ChallengeSettings.feedback atanmışsa çalışma anında ekler (sahnede yoktur).
/// </summary>
public class ChallengeFeedback : MonoBehaviour
{
    ChallengeFeedbackSettings settings;
    ChallengeManager challenge;
    TemariController temari;
    TemariRiverStain river;
    GameManager game;
    AudioSource riverLoop;
    TemariFeedback temariFeedback;
    float riverFade;
    readonly List<MochiBounce> mochis = new List<MochiBounce>();

    const float RiverFadeSeconds = 0.2f;     // kesilme sesi (klik) çıkmasın

    public void Bind(ChallengeFeedbackSettings s) => settings = s;

    void Start()
    {
        if (settings == null) { enabled = false; return; }
        challenge = ChallengeManager.Instance;
        temari = FindObjectOfType<TemariController>();
        if (temari != null) temari.TryGetComponent(out temariFeedback);
        game = GameManager.Instance;

        if (challenge != null)
        {
            challenge.CollectibleCollected += OnCollected;
            challenge.ScoreGoalReached += OnScoreGoal;
            challenge.GoalsMet += OnGoalsMet;
        }
        if (temari != null)
        {
            temari.AirJumped += OnAirJump;
            temari.AirDashed += OnAirDash;
            temari.AirAbilitiesRestored += OnAirRestored;
        }
        foreach (MochiBounce m in FindObjectsOfType<MochiBounce>())
        {
            mochis.Add(m);
            m.Bounced += OnMochi;
        }
        if (game != null) game.PauseChanged += OnPause;
        Invoke(nameof(HookRiver), 0f);      // nehir boyaması ArenaPlayer.Start'ta eklenir
    }

    void HookRiver()
    {
        if (temari == null || !temari.TryGetComponent(out river)) return;
        river.RiverEntered += OnRiverEnter;
        river.RiverExited += OnRiverExit;
        if (FeedbackPlayer.Instance != null) riverLoop = FeedbackPlayer.Instance.CreateLoop(settings.riverLoop, temari.transform);
    }

    void OnDestroy()
    {
        if (challenge != null)
        {
            challenge.CollectibleCollected -= OnCollected;
            challenge.ScoreGoalReached -= OnScoreGoal;
            challenge.GoalsMet -= OnGoalsMet;
        }
        if (temari != null)
        {
            temari.AirJumped -= OnAirJump;
            temari.AirDashed -= OnAirDash;
            temari.AirAbilitiesRestored -= OnAirRestored;
        }
        foreach (MochiBounce m in mochis) if (m != null) m.Bounced -= OnMochi;
        if (game != null) game.PauseChanged -= OnPause;
        if (river != null) { river.RiverEntered -= OnRiverEnter; river.RiverExited -= OnRiverExit; }
    }

    void Update()
    {
        // Suyun içinde yuvarlanma sesi susar; yalnız su sesi duyulur.
        bool inRiver = river != null && river.InRiver;
        if (temariFeedback != null) temariFeedback.RollMuted = inRiver;
        if (riverLoop == null || temari == null || FeedbackPlayer.Instance == null) return;
        float speed01 = inRiver ? Mathf.Clamp01(temari.Speed / Mathf.Max(0.1f, settings.riverLoop.fullSpeed)) : 0f;
        FeedbackPlayer.Instance.UpdateLoop(riverLoop, settings.riverLoop, speed01);
        riverFade = Time.timeScale > 0f ? Mathf.MoveTowards(riverFade, inRiver ? 1f : 0f, Time.deltaTime / RiverFadeSeconds) : 0f;
        riverLoop.volume *= riverFade;
    }

    Vector3 PlayerPos => temari != null ? temari.transform.position : transform.position;

    void OnCollected(ChallengeCollectible c, int points, bool firstOfType)
    {
        CollectibleDefinition d = c.Definition;
        bool own = d != null && d.collectCue != null && ((d.collectCue.clips != null && d.collectCue.clips.Length > 0) || d.collectCue.effect != null);
        FeedbackPlayer.Play(own ? d.collectCue : settings.collect, c.transform.position);
        if (d != null && d.countsAsRareReward) FeedbackPlayer.Play(settings.rareFound, c.transform.position);
        else if (firstOfType) FeedbackPlayer.Play(settings.firstFind, c.transform.position);
    }

    void OnScoreGoal() => FeedbackPlayer.Play(settings.scoreGoalReached, PlayerPos);
    void OnGoalsMet() => FeedbackPlayer.Play(settings.plateOpened, PlayerPos);
    void OnAirJump() => FeedbackPlayer.Play(settings.airJump, PlayerPos);
    void OnAirDash() => FeedbackPlayer.Play(settings.airDash, PlayerPos);
    void OnAirRestored() => FeedbackPlayer.Play(settings.airRestored, PlayerPos);
    void OnMochi(float speed) => FeedbackPlayer.Play(settings.mochiBounce, PlayerPos, Mathf.Clamp01(speed / settings.mochiFullSpeed));
    void OnRiverEnter() => FeedbackPlayer.Play(settings.riverEnter, PlayerPos);
    void OnRiverExit() => FeedbackPlayer.Play(settings.riverExit, PlayerPos);
    void OnPause(bool paused) => FeedbackPlayer.Play(paused ? settings.pauseOpen : settings.pauseClose, PlayerPos);
}
