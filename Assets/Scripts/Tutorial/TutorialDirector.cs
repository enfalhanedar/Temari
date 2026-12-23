using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Öğretici akışı (Challenge ve Adventure için ortak; şimdilik yalnız Challenge kurar).
/// - İlk girişte giriş kartı: açıkken Time.timeScale 0 (süre akmaz), Enter ile kapanır.
/// - Aynı anda tek ipucu; öncelik, ön koşul, olay ve yakınlık tetikleyicileri; ipuçları arası boşluk.
/// - Eylemler (Notify) oturum boyunca birikir: istenen eylem önceden yapılmışsa ipucu hiç gösterilmez,
///   gösterilirken yapılırsa onay işaretiyle kapanır. "move" ve "look" burada ölçülür.
/// - Kalıcı kayıt TutorialProgress'te; öğretici kapalıysa yalnız hedef kartı görünür.
/// Level köprüsü Bind ile kurar, olayları Notify ile, yakınlık hedeflerini RegisterTargets ile verir.
/// </summary>
public class TutorialDirector : MonoBehaviour
{
    public static TutorialDirector Instance { get; private set; }

    /// <summary>Bir eylem ya da oyun olayını bildirir (ör. "jump", "collect", ileride "poison", "cleanse").</summary>
    public static void Notify(string key)
    {
        if (Instance != null) Instance.OnNotify(key);
    }

    /// <summary>Hedef kartının metni (boş/null = gizli). Köprü verir; her karede okunur.</summary>
    public Func<string> Objective;

    public TutorialContent Content => content;
    public bool IntroOpen { get; private set; }

    TutorialContent content;
    Transform player;
    TutorialView view;
    HelpPanel help;

    /// <summary>Yardım paneli (içerikte kapalıysa ya da skin yoksa null).</summary>
    public HelpPanel Help => help;
    /// <summary>Metindeki {target} gibi anahtarları level köprüsü doldurur (Yardım hedef metni).</summary>
    public Func<string, string> FillTokens;
    /// <summary>Yardımdaki teslim koşullarını değerlendirir (key → sağlandı mı). Level köprüsü atar.</summary>
    public Func<string, bool> RequirementMet;

    readonly HashSet<string> actions = new HashSet<string>();
    readonly HashSet<string> sessionDone = new HashSet<string>();
    readonly Dictionary<string, float> eventTimes = new Dictionary<string, float>();
    readonly Dictionary<string, Func<IEnumerable<Component>>> providers = new Dictionary<string, Func<IEnumerable<Component>>>();
    readonly Dictionary<string, List<Transform>> targets = new Dictionary<string, List<Transform>>();
    readonly HashSet<string> nearKeys = new HashSet<string>();
    // Kalıcı kayıt önbelleği (P8): tamamlanmış ipuçları ve açık/kapalı tercihi her karede PlayerPrefs'ten okunmaz.
    // Kayıtlar yalnız TutorialProgress üzerinden değişir; Changed (Enabled, ResetAll) gelince önbellek boşalır.
    readonly Dictionary<string, bool> persistedState = new Dictionary<string, bool>();
    bool? enabledCache;
    bool? proximityPending;

    TutorialHint active;
    float activeTime;
    bool completing;
    float completeTimer;
    float gapTimer;
    float startTimer;
    float proximityTimer, refreshTimer;
    Vector3 lastPos;
    bool hasLastPos;
    float moved, looked;
    bool introChecked;
    GameManager game;

    public void Bind(TutorialContent tutorial, Transform playerTransform, UiTheme theme)
    {
        content = tutorial;
        player = playerTransform;
        view = gameObject.AddComponent<TutorialView>();
        view.Build(theme, content);
        if (content.showHelp && content.skin != null)
        {
            help = gameObject.AddComponent<HelpPanel>();
            help.Build(view.Root, content, theme, content.skin, s => FillTokens != null ? FillTokens(s) : s, () => Objective?.Invoke(), key => RequirementMet != null && RequirementMet(key));
            // Oyun sırasında Alt basılıyken imleç serbest: ? butonuna tıklanabilir, bakış ve hareket bozulmaz.
            TemariCamera.AllowCursorHold = true;
        }
        startTimer = content.startDelay;
    }

    /// <summary>Yakınlık hedefleri: anahtar ve bu anahtarın nesnelerini bulan fonksiyon (aralıkla yeniden çağrılır).</summary>
    public void RegisterTargets(string key, Func<IEnumerable<Component>> provider)
    {
        providers[key] = provider;
        refreshTimer = 0f;
    }

    void Awake() => Instance = this;

    void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.PauseChanged += OnPauseChanged;
        TutorialProgress.Changed += OnProgressChanged;
    }

    void OnDestroy()
    {
        if (game != null) game.PauseChanged -= OnPauseChanged;
        TutorialProgress.Changed -= OnProgressChanged;
        if (IntroOpen) Time.timeScale = 1f;
        if (Instance == this) Instance = null;
    }

    bool Playing => game == null || (game.State == GameState.Playing && !game.IsPaused);

    void OnPauseChanged(bool paused)
    {
        // Pause'dan dönüş zamanı 1'e çeker; giriş kartı açıksa oyun durmaya devam eder.
        if (!paused && IntroOpen) Time.timeScale = 0f;
    }

    void OnProgressChanged()
    {
        InvalidateProgress();
        if (!TutorialEnabled) { CloseIntro(false); HideActive(false); }
    }

    void InvalidateProgress()
    {
        persistedState.Clear();
        enabledCache = null;
        proximityPending = null;
    }

    bool TutorialEnabled
    {
        get
        {
            if (enabledCache == null) enabledCache = TutorialProgress.Enabled;
            return enabledCache.Value;
        }
    }

    /// <summary>Henüz bitmemiş bir yakınlık ipucu var mı? Yoksa sahne taramaları ve mesafe kontrolü atlanır.</summary>
    bool ProximityPending
    {
        get
        {
            if (proximityPending == null)
            {
                bool pending = false;
                foreach (TutorialHint h in content.hints)
                    if (h != null && h.trigger == TutorialTrigger.Proximity && !IsDone(h)) { pending = true; break; }
                proximityPending = pending;
            }
            return proximityPending.Value;
        }
    }

    void OnNotify(string key)
    {
        if (string.IsNullOrEmpty(key)) return;
        actions.Add(key);
        eventTimes[key] = Time.time;
        if (active != null && !completing && Satisfied(active)) Complete();
    }

    // ------------------------------------------------------------------ döngü

    void Update()
    {
        if (content == null) return;
        if (view != null)
        {
            view.SetObjective(content.showObjective ? content.objectiveHeader : null, Objective != null ? Objective() : null);
            view.SetHintVisible(Playing && !IntroOpen);
        }
        if (help != null)
        {
            // Modal değil: süre ve oyun akar. Giriş kartı, pause ve sonuç ekranında gizlenir; ilerlemeye dokunmaz.
            help.SetVisible(Playing && !IntroOpen);
            if (TemariInput.HelpPressed && Playing && !IntroOpen) help.Toggle();
        }

        if (!introChecked && game != null && game.State == GameState.Playing)
        {
            introChecked = true;
            if (content.showIntro && TutorialEnabled && !TutorialProgress.IsDone(content.profileId, "intro")) OpenIntro();
        }
        if (IntroOpen)
        {
            if (TemariInput.ConfirmPressed && !game.IsPaused) CloseIntro(true);
            return;
        }
        if (!Playing) return;

        TrackActions();
        if (!TutorialEnabled) return;
        UpdateTargets();

        if (startTimer > 0f) { startTimer -= Time.deltaTime; return; }

        if (active != null)
        {
            if (completing)
            {
                completeTimer -= Time.deltaTime;
                if (completeTimer <= 0f) HideActive(true);
                return;
            }
            activeTime += Time.deltaTime;
            if (active.duration > 0f && activeTime >= active.duration) { HideActive(true); return; }
            // Süresiz bir ipucunu daha önemli bir bağlamsal ipucu geçici olarak böler.
            if (active.duration <= 0f)
            {
                TutorialHint urgent = Pick(active.priority);
                if (urgent != null) { HideActive(false); Show(urgent); }
            }
            return;
        }

        if (gapTimer > 0f) { gapTimer -= Time.deltaTime; return; }
        TutorialHint next = Pick(int.MinValue);
        if (next != null) Show(next);
    }

    void TrackActions()
    {
        if (player != null)
        {
            Vector3 p = player.position;
            if (hasLastPos)
            {
                Vector3 d = p - lastPos; d.y = 0f;
                // Işınlanma (respawn) sayılmaz.
                if (d.magnitude < 3f) moved += d.magnitude;
            }
            lastPos = p; hasLastPos = true;
            if (moved >= content.moveDistance && !actions.Contains("move")) OnNotify("move");
        }
        if (!actions.Contains("look"))
        {
            Vector2 l = TemariInput.Look;
            looked += Mathf.Abs(l.x) + Mathf.Abs(l.y);
            if (looked >= content.lookAmount) OnNotify("look");
        }
    }

    void UpdateTargets()
    {
        // Bütün yakınlık ipuçları bittiyse hedef taraması (FindObjectsOfType) ve mesafe kontrolü gereksiz.
        if (!ProximityPending) { nearKeys.Clear(); return; }
        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = content.targetRefresh;
            foreach (var p in providers)
            {
                if (!targets.TryGetValue(p.Key, out List<Transform> list)) targets[p.Key] = list = new List<Transform>();
                list.Clear();
                IEnumerable<Component> found = null;
                try { found = p.Value(); } catch (Exception e) { Debug.LogException(e, this); }
                if (found != null) foreach (Component c in found) if (c != null) list.Add(c.transform);
            }
        }
        proximityTimer -= Time.deltaTime;
        if (proximityTimer > 0f || player == null) return;
        proximityTimer = content.proximityInterval;
        nearKeys.Clear();
        foreach (TutorialHint h in content.hints)
        {
            if (h == null || h.trigger != TutorialTrigger.Proximity) continue;
            foreach (string key in Keys(h.triggerKey))
                if (targets.TryGetValue(key, out List<Transform> list) && AnyNear(list, h.radius)) nearKeys.Add(key + "@" + h.id);
        }
    }

    bool AnyNear(List<Transform> list, float radius)
    {
        Vector3 p = player.position;
        float r2 = radius * radius;
        foreach (Transform t in list)
            if (t != null && t.gameObject.activeInHierarchy && (t.position - p).sqrMagnitude <= r2) return true;
        return false;
    }

    // ------------------------------------------------------------------ seçim

    /// <summary>Uygun ipuçları arasından önceliği minPriority'den yüksek olanların en önemlisi.</summary>
    TutorialHint Pick(int minPriority)
    {
        TutorialHint best = null;
        foreach (TutorialHint h in content.hints)
        {
            if (h == null || h == active || h.priority <= minPriority || IsDone(h)) continue;
            if (!RequirementsMet(h) || !Triggered(h)) continue;
            // İstenen eylem zaten yapıldıysa göstermeye gerek yok.
            if (h.completeOn != null && h.completeOn.Length > 0 && Satisfied(h)) { MarkDone(h); continue; }
            if (best == null || h.priority > best.priority) best = h;
        }
        return best;
    }

    bool IsDone(TutorialHint h)
    {
        if (sessionDone.Contains(h.id)) return true;
        if (!h.persistent) return false;
        if (persistedState.TryGetValue(h.id, out bool done)) return done;
        // Kayıt yalnız MarkDone ve TutorialProgress (Changed) ile değişir; ikisi de önbelleği günceller.
        done = TutorialProgress.IsDone(content.profileId, h.id);
        persistedState[h.id] = done;
        return done;
    }

    bool RequirementsMet(TutorialHint h)
    {
        if (h.requires == null) return true;
        foreach (string id in h.requires)
        {
            if (string.IsNullOrEmpty(id)) continue;
            TutorialHint r = content.Find(id);
            if (r != null && !IsDone(r)) return false;
        }
        return true;
    }

    bool Triggered(TutorialHint h)
    {
        switch (h.trigger)
        {
            case TutorialTrigger.Start: return true;
            case TutorialTrigger.Event:
                foreach (string key in Keys(h.triggerKey))
                    if (eventTimes.TryGetValue(key, out float t) && Time.time - t <= content.eventWindow) return true;
                return false;
            case TutorialTrigger.Proximity:
                foreach (string key in Keys(h.triggerKey)) if (nearKeys.Contains(key + "@" + h.id)) return true;
                return false;
        }
        return false;
    }

    bool Satisfied(TutorialHint h)
    {
        if (h.completeOn == null || h.completeOn.Length == 0) return false;
        foreach (string k in h.completeOn) if (!string.IsNullOrEmpty(k) && !actions.Contains(k)) return false;
        return true;
    }

    static IEnumerable<string> Keys(string s)
    {
        if (string.IsNullOrEmpty(s)) yield break;
        foreach (string k in s.Split('|')) { string t = k.Trim(); if (t.Length > 0) yield return t; }
    }

    // ------------------------------------------------------------------ gösterim

    void Show(TutorialHint h)
    {
        active = h;
        activeTime = 0f;
        completing = false;
        view?.ShowHint(h.title, h.text);
    }

    void Complete()
    {
        completing = true;
        completeTimer = content.completeHold;
        view?.CompleteHint();
    }

    void HideActive(bool finished)
    {
        if (active == null) return;
        if (finished) MarkDone(active);
        active = null;
        completing = false;
        gapTimer = content.hintGap;
        view?.HideHint();
    }

    void MarkDone(TutorialHint h)
    {
        sessionDone.Add(h.id);
        if (h.persistent)
        {
            TutorialProgress.MarkDone(content.profileId, h.id);
            persistedState[h.id] = true;
        }
        if (h.trigger == TutorialTrigger.Proximity) proximityPending = null;
    }

    void OpenIntro()
    {
        IntroOpen = true;
        Time.timeScale = 0f;
        // Top, sahne yüklenirken yere inişin deformasyonuyla donmasın: doğal dinlenme şekli.
        if (player != null && player.TryGetComponent(out TemariSoftBody soft)) soft.SettleToRest();
        view?.ShowIntro(content.introTitle, content.introBody, content.introPrompt);
    }

    void CloseIntro(bool save)
    {
        if (!IntroOpen) return;
        IntroOpen = false;
        if (save) TutorialProgress.MarkDone(content.profileId, "intro");
        if (game == null || (game.State == GameState.Playing && !game.IsPaused)) Time.timeScale = 1f;
        view?.HideIntro();
    }
}
