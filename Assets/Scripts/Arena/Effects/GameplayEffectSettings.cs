using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oynanış efekt sisteminin genel ayarları (Challenge Mode; Assets/Settings/Arena/GameplayEffects_Arena.asset).
/// ArenaPlayerSettings.gameplayEffects'e atanınca ArenaPlayer oyun başında topa GameplayEffectController ekler.
/// Değer sınırları, efektler ne kadar yığılırsa yığılsın taban değerlerin kontrolsüz büyümesini önler.
/// </summary>
[CreateAssetMenu(fileName = "GameplayEffects", menuName = "Temari/SE417/Gameplay Effect Settings")]
public class GameplayEffectSettings : ScriptableObject
{
    [System.Serializable]
    public class StatLimit
    {
        public EffectStat stat;
        [Tooltip("Tüm efektler birleştikten sonraki en düşük ve en yüksek çarpan.")]
        public Vector2 range = new Vector2(0.5f, 1.5f);
    }

    [Tooltip("Kapalıysa Apply hiçbir şey yapmaz.")]
    public bool effectsEnabled = true;
    [Tooltip("Aynı anda en fazla etkin efekt (kaynak başına ayrı sayılır). Dolunca yeni efekt reddedilir.")]
    [Min(1)] public int maxActiveEffects = 8;
    [Tooltip("Birleşik çarpan sınırları. Listede olmayan değer 0.25–3 arasında tutulur.")]
    public List<StatLimit> limits = new List<StatLimit>
    {
        new StatLimit { stat = EffectStat.MoveSpeed, range = new Vector2(0.5f, 1.5f) },
        new StatLimit { stat = EffectStat.Acceleration, range = new Vector2(0.5f, 1.75f) },
        new StatLimit { stat = EffectStat.JumpHeight, range = new Vector2(0.5f, 1.6f) },
        new StatLimit { stat = EffectStat.ScoreMultiplier, range = new Vector2(0.5f, 3f) },
    };

    [Header("Kaynaklar")]
    [Tooltip("Sakura nehrinin içindeyken uygulanan efekt (duration 0 önerilir: nehirden çıkınca kalkar). Boş = nehir efekti yok; " +
             "pembe boyama bundan bağımsızdır.")]
    public GameplayEffectDefinition riverEffect;
    [Tooltip("Oyun Won ya da Lost olunca tüm efektleri kaldır.")]
    public bool clearOnSessionEnd = true;

    public Vector2 Limit(EffectStat stat)
    {
        foreach (StatLimit l in limits) if (l.stat == stat) return l.range;
        return new Vector2(0.25f, 3f);
    }
}
