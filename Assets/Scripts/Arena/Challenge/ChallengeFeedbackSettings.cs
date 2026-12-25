using UnityEngine;

/// <summary>
/// Challenge Mode'a özel ses ve VFX bağlantıları (Assets/Art/Arena/ArtKit/Feedback/ChallengeFeedback.asset, sanat tarafı doldurur).
/// Temel hareket, hasar, düşman, malzeme ve sonuç sesleri arenanın FeedbackSettings kopyasındadır
/// (ArtKit/Feedback/FeedbackSettings_Arena.asset, mevcut TemariFeedback / GameFeedback / HazardFeedback çalar).
/// Burada yalnız Challenge'a özgü olaylar vardır. Boş bırakılan her cue sessizce atlanır; eksik referans hatası olmaz.
/// </summary>
[CreateAssetMenu(fileName = "ChallengeFeedback", menuName = "Temari/SE417/Challenge Feedback")]
public class ChallengeFeedbackSettings : ScriptableObject
{
    [Header("Havada yetenekler")]
    public FeedbackCue airJump = new FeedbackCue();
    public FeedbackCue airDash = new FeedbackCue();
    [Tooltip("Havada haklar yenilendi (iniş ya da mochi).")]
    public FeedbackCue airRestored = new FeedbackCue { volume = 0.4f };

    [Header("Mochi")]
    [Tooltip("Mochi sekişi. Şiddet sekme hızına göre ölçeklenir (mochiFullSpeed).")]
    public FeedbackCue mochiBounce = new FeedbackCue();
    [Min(0.1f)] public float mochiFullSpeed = 12f;

    [Header("Toplanabilirler (türün kendi collectCue'su varsa o çalar)")]
    public FeedbackCue collect = new FeedbackCue();
    [Tooltip("Bir türün ilk bulunuşu (çeşitlilik bonusu).")]
    public FeedbackCue firstFind = new FeedbackCue { spatial = false };
    [Tooltip("Nadir ödül (Kin-Temari).")]
    public FeedbackCue rareFound = new FeedbackCue { spatial = false };
    // Tam set bonusu kaldırıldı (2026-12-25): çalınmaz. ArtKit asset alanı korunur.
    public FeedbackCue fullSet = new FeedbackCue { spatial = false };

    [Header("Hedefler")]
    public FeedbackCue scoreGoalReached = new FeedbackCue { spatial = false };
    [Tooltip("İki hedef tamam, tabak açıldı.")]
    public FeedbackCue plateOpened = new FeedbackCue { spatial = false };

    [Header("Sakura nehri")]
    public FeedbackCue riverEnter = new FeedbackCue();
    public FeedbackCue riverExit = new FeedbackCue();
    [Tooltip("Nehirdeyken çalan sürekli ses; hızla değişir.")]
    public LoopCue riverLoop = new LoopCue();

    [Header("Menüler")]
    [Tooltip("Pause açılınca/kapanınca (2D).")]
    public FeedbackCue pauseOpen = new FeedbackCue { spatial = false };
    public FeedbackCue pauseClose = new FeedbackCue { spatial = false };
}
