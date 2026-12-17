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
    readonly List<MochiBounce> mochis = new List<MochiBounce>();

    public void Bind(ChallengeFeedbackSettings s) => settings = s;

    void Start()
    {
        if (settings == null) { enabled = false; return; }
        challenge = ChallengeManager.Instance;
        temari = FindObjectOfType<TemariController>();
        game = GameManager.Instance;

        if (challenge != null)
        {
            challenge.CollectibleCollected += OnCollected;
            challenge.FullSetCompleted += OnFullSet;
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
            challenge.FullSetCompleted -= OnFullSet;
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
        if (riverLoop == null || temari == null) return;
        float speed01 = river != null && river.InRiver ? Mathf.Clamp01(temari.Speed / Mathf.Max(0.1f, settings.riverLoop.fullSpeed)) : 0f;
        FeedbackPlayer.Instance.UpdateLoop(riverLoop, settings.riverLoop, speed01);
        if (river == null || !river.InRiver) riverLoop.volume = 0f;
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

    void OnFullSet() => FeedbackPlayer.Play(settings.fullSet, PlayerPos);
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
