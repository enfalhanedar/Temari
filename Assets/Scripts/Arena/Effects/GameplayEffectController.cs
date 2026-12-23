using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Topun üzerindeki geçici oynanış efektlerini yönetir (Challenge Mode). ArenaPlayer oyun başında ekler; sahnede yoktur.
/// - Apply / Remove / RemoveFrom / ClearAll; süre, yığılma ve yenileme kuralları tanımdan gelir.
/// - Değer değiştiricileri birleştirip GameplayEffectSettings sınırlarıyla kısıtlar ve TemariController.SetEffectScales'e
///   verir. Taban ayar asset'leri hiçbir zaman değişmez; son efekt kalkınca çarpanlar 1'e döner.
/// - Kaynaklar: GameplayEffectZone, CollectibleDefinition.grantedEffect (ChallengeManager), Sakura nehri
///   (GameplayEffectSettings.riverEffect, TemariRiverStain olayları) ve kod (Apply).
/// - Sahne kapanınca ve oturum bitince (clearOnSessionEnd) her efektin OnRemoved'ı çalışır; eski durum kalmaz.
/// </summary>
[DisallowMultipleComponent]
public class GameplayEffectController : MonoBehaviour
{
    /// <summary>Sahnedeki oyuncunun denetleyicisi (yoksa null).</summary>
    public static GameplayEffectController Player { get; private set; }

    GameplayEffectSettings settings;
    readonly List<ActiveGameplayEffect> active = new List<ActiveGameplayEffect>();
    readonly GameplayEffectContext context = new GameplayEffectContext();
    readonly Dictionary<EffectStat, float> stats = new Dictionary<EffectStat, float>();
    GameManager game;
    UnityEngine.Object riverSource;

    public IReadOnlyList<ActiveGameplayEffect> Active => active;

    /// <summary>Efekt eklendi (yeni kayıt).</summary>
    public event Action<ActiveGameplayEffect> EffectApplied;
    /// <summary>Etkin efekt yenilendi, uzatıldı ya da yığıldı.</summary>
    public event Action<ActiveGameplayEffect> EffectRefreshed;
    /// <summary>Efekt kaldırıldı (süre, kaynak ya da sıfırlama).</summary>
    public event Action<ActiveGameplayEffect> EffectRemoved;
    /// <summary>Etkin efekt listesi ya da birleşik değerler değişti (HUD için).</summary>
    public event Action Changed;

    public void Bind(GameplayEffectSettings s)
    {
        settings = s;
        context.Controller = this;
        context.Movement = GetComponent<TemariController>();
        context.Health = GetComponent<TemariHealth>();
        context.Body = GetComponent<Rigidbody>();
        if (context.Health != null) { context.Health.Respawned -= OnRespawned; context.Health.Respawned += OnRespawned; }
        Player = this;
        Recalculate();
    }

    void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.StateChanged += OnStateChanged;
        // Nehir boyaması ArenaPlayer.Start'ta eklenir; bu Start ondan sonra da önce de çalışabilir, bu yüzden bir kare sonra bağlanır.
        Invoke(nameof(HookRiver), 0f);
    }

    void HookRiver()
    {
        if (!TryGetComponent(out TemariRiverStain river)) return;
        context.RiverStain = river;
        riverSource = river;
        river.RiverEntered += OnRiverEntered;
        river.RiverExited += OnRiverExited;
        if (river.InRiver) OnRiverEntered();
    }

    void OnDestroy()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
        if (context.Health != null) context.Health.Respawned -= OnRespawned;
        if (context.RiverStain != null)
        {
            context.RiverStain.RiverEntered -= OnRiverEntered;
            context.RiverStain.RiverExited -= OnRiverExited;
        }
        ClearAll();
        if (Player == this) Player = null;
    }

    void OnStateChanged(GameState state)
    {
        if (settings != null && settings.clearOnSessionEnd && (state == GameState.Won || state == GameState.Lost)) ClearAll();
    }

    /// <summary>Respawn: tanımında clearOnRespawn açık olan efektler kalkar (ör. Dokukinoko zehri); diğerleri aynı kalır.</summary>
    void OnRespawned()
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i].Definition != null && active[i].Definition.clearOnRespawn) RemoveAt(i, true);
    }

    void OnRiverEntered() { if (settings != null && settings.riverEffect != null) Apply(settings.riverEffect, riverSource); }
    void OnRiverExited() { if (settings != null && settings.riverEffect != null) Remove(settings.riverEffect, riverSource); }

    // ------------------------------------------------------------------ API

    /// <summary>
    /// Efekti uygular. source: kaynağı (aynı tanım iki kaynaktan ayrı kayıt olur; null = ortak). magnitude &lt; 0: tanımın değeri.
    /// Uygulanan ya da yenilenen kaydı döndürür; reddedilirse null.
    /// </summary>
    public ActiveGameplayEffect Apply(GameplayEffectDefinition definition, UnityEngine.Object source = null, float magnitude = -1f)
    {
        if (definition == null || settings == null || !settings.effectsEnabled) return null;
        float m = magnitude >= 0f ? magnitude : definition.magnitude;

        ActiveGameplayEffect existing = Find(definition, source);
        if (existing != null)
        {
            switch (definition.stacking)
            {
                case EffectStacking.Ignore:
                    return existing;
                case EffectStacking.Replace:
                    RemoveAt(active.IndexOf(existing), false);
                    break;
                case EffectStacking.Extend:
                    existing.TimeLeft = Mathf.Min(definition.maxDuration, existing.TimeLeft + definition.duration);
                    return Refreshed(existing, m);
                case EffectStacking.Stack:
                    existing.Stacks = Mathf.Min(definition.maxStacks, existing.Stacks + 1);
                    existing.TimeLeft = definition.duration;
                    return Refreshed(existing, m);
                default:
                    existing.TimeLeft = definition.duration;
                    return Refreshed(existing, m);
            }
        }

        if (active.Count >= settings.maxActiveEffects) return null;
        var effect = new ActiveGameplayEffect { Definition = definition, Source = source, Magnitude = m, TimeLeft = definition.duration };
        active.Add(effect);
        if (definition.attachedVfx != null) effect.vfx = Instantiate(definition.attachedVfx, transform.position, Quaternion.identity, transform);
        FeedbackPlayer.Play(definition.appliedCue, transform.position);
        foreach (GameplayEffectBehaviour b in definition.behaviours) if (b != null) b.OnApplied(effect, context);
        Recalculate();
        EffectApplied?.Invoke(effect);
        Changed?.Invoke();
        return effect;
    }

    ActiveGameplayEffect Refreshed(ActiveGameplayEffect e, float magnitude)
    {
        e.Magnitude = magnitude;
        foreach (GameplayEffectBehaviour b in e.Definition.behaviours) if (b != null) b.OnRefreshed(e, context);
        Recalculate();
        EffectRefreshed?.Invoke(e);
        Changed?.Invoke();
        return e;
    }

    /// <summary>Bu kaynaktan gelen efekti kaldırır.</summary>
    public void Remove(GameplayEffectDefinition definition, UnityEngine.Object source = null)
    {
        ActiveGameplayEffect e = Find(definition, source);
        if (e != null) RemoveAt(active.IndexOf(e), true);
    }

    /// <summary>Bir kaynağın bütün efektlerini kaldırır (ör. bölge kapanınca).</summary>
    public void RemoveFrom(UnityEngine.Object source)
    {
        for (int i = active.Count - 1; i >= 0; i--)
            if (active[i].Source == source) RemoveAt(i, true);
    }

    /// <summary>Bütün efektleri kaldırır (oturum sıfırlama). Çarpanlar 1'e döner.</summary>
    public void ClearAll()
    {
        for (int i = active.Count - 1; i >= 0; i--) RemoveAt(i, true);
        Recalculate();
    }

    public bool Has(GameplayEffectDefinition definition)
    {
        foreach (ActiveGameplayEffect e in active) if (e.Definition == definition) return true;
        return false;
    }

    /// <summary>Birleşik ve sınırlanmış çarpan (çarpan değerleri için 1 = değişmez).</summary>
    public float GetStat(EffectStat stat) => stats.TryGetValue(stat, out float v) ? v : 1f;

    // ------------------------------------------------------------------ iç işler

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f || active.Count == 0) return;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (i >= active.Count) continue;            // bir davranış başka efektleri kaldırmış olabilir
            ActiveGameplayEffect e = active[i];
            foreach (GameplayEffectBehaviour b in e.Definition.behaviours) if (b != null) b.OnTick(e, context, dt);
            if (!e.IsTimed) continue;
            e.TimeLeft -= dt;
            if (e.TimeLeft <= 0f && active.Contains(e)) RemoveAt(active.IndexOf(e), true);
        }
    }

    ActiveGameplayEffect Find(GameplayEffectDefinition definition, UnityEngine.Object source)
    {
        foreach (ActiveGameplayEffect e in active) if (e.Definition == definition && e.Source == source) return e;
        return null;
    }

    void RemoveAt(int index, bool notify)
    {
        if (index < 0 || index >= active.Count) return;
        ActiveGameplayEffect e = active[index];
        active.RemoveAt(index);
        if (e.vfx != null) Destroy(e.vfx);
        foreach (GameplayEffectBehaviour b in e.Definition.behaviours)
        {
            if (b == null) continue;
            try { b.OnRemoved(e, context); }
            catch (Exception ex) { Debug.LogException(ex, this); }     // bir davranışın hatası diğer temizliği durdurmasın
        }
        if (!notify) return;
        if (this != null && isActiveAndEnabled) FeedbackPlayer.Play(e.Definition.expiredCue, transform.position);
        Recalculate();
        EffectRemoved?.Invoke(e);
        Changed?.Invoke();
    }

    void Recalculate()
    {
        stats.Clear();
        foreach (EffectStat stat in (EffectStat[])Enum.GetValues(typeof(EffectStat)))
        {
            float mul = 1f, add = 0f;
            foreach (ActiveGameplayEffect e in active)
                foreach (EffectStatModifier mod in e.Definition.modifiers)
                {
                    if (mod.stat != stat) continue;
                    float v = mod.amount * e.Magnitude * e.Stacks;
                    if (mod.additive) add += v; else mul *= 1f + v;
                }
            Vector2 limit = settings != null ? settings.Limit(stat) : new Vector2(0.25f, 3f);
            stats[stat] = Mathf.Clamp(Mathf.Max(0f, mul) + add, limit.x, limit.y);
        }
        if (context.Movement != null)
            context.Movement.SetEffectScales(GetStat(EffectStat.MoveSpeed), GetStat(EffectStat.Acceleration), GetStat(EffectStat.JumpHeight));
    }
}
