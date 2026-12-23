using System.Collections.Generic;
using UnityEngine;

/// <summary>Efektlerin değiştirebildiği oyuncu değerleri. Taban ayar asset'leri değişmez; çarpanlar çalışma anında uygulanır.</summary>
public enum EffectStat { MoveSpeed, Acceleration, JumpHeight, ScoreMultiplier }

/// <summary>Aynı efekt yeniden uygulanınca ne olur.</summary>
public enum EffectStacking
{
    /// <summary>Süre baştan başlar (varsayılan).</summary>
    Refresh,
    /// <summary>Süre eklenir (maxDuration'a kadar).</summary>
    Extend,
    /// <summary>Yığın sayısı artar (maxStacks'e kadar) ve süre baştan başlar; değiştiriciler yığınla ölçeklenir.</summary>
    Stack,
    /// <summary>Etkin olan kaldırılır, yenisi baştan uygulanır (davranışların OnRemoved/OnApplied'ı yeniden çalışır).</summary>
    Replace,
    /// <summary>Etkinken yeni uygulama yok sayılır.</summary>
    Ignore,
}

/// <summary>Bir değerin değişimi. Multiply: çarpan = 1 + amount × magnitude × yığın. Add: amount × magnitude × yığın eklenir.</summary>
[System.Serializable]
public class EffectStatModifier
{
    public EffectStat stat;
    public bool additive;
    [Tooltip("Multiply: +0.2 = %20 artış, -0.3 = %30 azalış. Add: doğrudan eklenen değer.")]
    public float amount;
}

/// <summary>
/// Geçici bir oynanış efektinin tanımı (Challenge Mode): süre, büyüklük, yığılma, değer değiştiricileri, davranışlar,
/// ses/VFX ve HUD bilgisi. Kaynağı toplanabilir, bölge (GameplayEffectZone), nehir ya da herhangi bir oyun olayı olabilir;
/// hepsi GameplayEffectController.Apply çağırır. Bu sürümde projede hiçbir efekt tanımı yoktur (yalnız altyapı).
/// Oluşturmak için: Create > Temari > SE417 > Gameplay Effect.
/// </summary>
[CreateAssetMenu(fileName = "Effect_", menuName = "Temari/SE417/Gameplay Effect")]
public class GameplayEffectDefinition : ScriptableObject
{
    [Header("Kimlik ve HUD")]
    public string displayName = "Effect";
    [Tooltip("HUD simgesi (isteğe bağlı).")]
    public Sprite icon;
    public Color hudColor = new Color(0.95f, 0.62f, 0.72f);
    [Tooltip("HUD'daki etkin efektler satırında gösterilsin mi.")]
    public bool showInHud = true;

    [Header("Süre")]
    [Tooltip("Süre (s, oyun zamanı; pause'da durur). 0 = kaynak kaldırana kadar (ör. bölgenin içindeyken).")]
    [Min(0f)] public float duration = 5f;
    public EffectStacking stacking = EffectStacking.Refresh;
    [Tooltip("Stack: en fazla yığın.")]
    [Min(1)] public int maxStacks = 3;
    [Tooltip("Extend: en uzun toplam kalan süre (s).")]
    [Min(0f)] public float maxDuration = 15f;
    [Tooltip("Oyuncu respawn olunca (TemariHealth.Respawned: düşme sonrası) bu efekt kalkar. Teleport tek başına kaldırmaz. " +
             "Kapalı = önceki davranış.")]
    public bool clearOnRespawn;

    [Header("Etki")]
    [Tooltip("Değiştiricilerin ve davranışların temel büyüklüğü. Kaynak Apply'da başka bir değer verebilir.")]
    public float magnitude = 1f;
    public List<EffectStatModifier> modifiers = new List<EffectStatModifier>();
    [Tooltip("Ek davranışlar (yetenek, can, görünüm vb.). GameplayEffectBehaviour'dan türeyen asset'ler.")]
    public List<GameplayEffectBehaviour> behaviours = new List<GameplayEffectBehaviour>();

    [Header("Ses ve VFX (isteğe bağlı, boşsa atlanır)")]
    public FeedbackCue appliedCue = new FeedbackCue();
    public FeedbackCue expiredCue = new FeedbackCue();
    [Tooltip("Efekt sürerken topa bağlı gösterilen prefab (ör. parçacık). Kaldırılınca silinir.")]
    public GameObject attachedVfx;
}
