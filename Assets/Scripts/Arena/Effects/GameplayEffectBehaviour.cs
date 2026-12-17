using UnityEngine;

/// <summary>
/// Bir efektin değer değiştiricilerle anlatılamayan kısmı için genişletme noktası (yetenek, can, görünüm, özel ses).
/// Asset'ler paylaşılır: durum tutulacaksa ActiveGameplayEffect.State kullanılır, alanlar değil. OnRemoved, efekt nasıl
/// biterse bitsin (süre, kaynak, oturum sıfırlama, sahne kapanışı) bir kez çağrılır; burada yapılan her değişiklik geri alınmalıdır.
/// </summary>
public abstract class GameplayEffectBehaviour : ScriptableObject
{
    public virtual void OnApplied(ActiveGameplayEffect effect, GameplayEffectContext context) { }
    /// <summary>Aynı efekt yeniden uygulandı (Refresh, Extend ya da Stack).</summary>
    public virtual void OnRefreshed(ActiveGameplayEffect effect, GameplayEffectContext context) { }
    /// <summary>Her kare, efekt sürerken (oyun zamanı).</summary>
    public virtual void OnTick(ActiveGameplayEffect effect, GameplayEffectContext context, float deltaTime) { }
    public virtual void OnRemoved(ActiveGameplayEffect effect, GameplayEffectContext context) { }
}

/// <summary>Davranışların erişebildiği oyuncu sistemleri. Hepsi null olabilir.</summary>
public class GameplayEffectContext
{
    public GameplayEffectController Controller;
    public TemariController Movement;
    public TemariHealth Health;
    public Rigidbody Body;
    public TemariRiverStain RiverStain;
    public ChallengeManager Challenge => ChallengeManager.Instance;
}

/// <summary>Etkin bir efektin çalışma anı durumu.</summary>
public class ActiveGameplayEffect
{
    public GameplayEffectDefinition Definition { get; internal set; }
    /// <summary>Efekti uygulayan nesne (bölge, toplanabilir, nehir...). Aynı tanım farklı kaynaklardan ayrı ayrı uygulanabilir.</summary>
    public Object Source { get; internal set; }
    public float Magnitude { get; internal set; }
    public int Stacks { get; internal set; } = 1;
    /// <summary>Kalan süre (s). Kalıcı (duration 0) efektte sonsuz.</summary>
    public float TimeLeft { get; internal set; }
    public bool IsTimed => Definition.duration > 0f;
    /// <summary>0..1, HUD için (kalıcıda 1).</summary>
    public float Remaining01 => IsTimed ? Mathf.Clamp01(TimeLeft / Mathf.Max(0.01f, Definition.stacking == EffectStacking.Extend ? Definition.maxDuration : Definition.duration)) : 1f;
    /// <summary>Davranışların kendi durumu için serbest alan.</summary>
    public object State;
    internal GameObject vfx;
}
