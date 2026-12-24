using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Challenge sonuç ekranı düzeni (yalnız arena; ChallengeManager ekler):
/// - Sonuç açılınca oynanış HUD'u (fiş, süre, kalpler, yetenekler, skor kartı) ve öğretici kartları sönerek gizlenir.
/// - "SERVED" mührü başlığın üstüne binmesin diye kartın sağ üst köşesinin dışına taşınır ve küçülür.
/// - Mühür daha sakin vurulur: kısa gecikme, hafif büyüklükten oturma, mürekkebin yayılması.
/// Adventure sonuç ekranı değişmez (EndScreenView.StampAnimation boşken orijinal animasyon).
/// </summary>
public class ChallengeResults : MonoBehaviour
{
    const float HideSeconds = 0.25f;
    const float StampDelay = 0.35f;
    const float StampSeconds = 0.32f;
    const float StampAngle = -9f;

    GameManager game;
    readonly System.Collections.Generic.List<CanvasGroup> hidden = new System.Collections.Generic.List<CanvasGroup>();

    void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.StateChanged += OnStateChanged;
        EndScreenView.StampAnimation = Stamp;
        PlaceSeal();
        InstallChangeDifficulty();
        // Görsel özet (büyük skor, rekor mührü, hedef çubuğu, ikonlu döküm, sayaçlar); skin yoksa metin dökümü kalır.
        gameObject.AddComponent<ChallengeResultsPanel>().Bind(ChallengeManager.Instance, FindObjectOfType<EndScreenView>(true));
    }

    // ------------------------------------------------------------------ Change Difficulty

    EndScreenView end;
    DifficultyScreenView difficultyScreen;

    /// <summary>
    /// Sonuç ekranına "Change Difficulty": ortak Reverie zorluk ekranını (DifficultyScreen.prefab) sonucun üstünde açar.
    /// Seçim kaydedilir ve arena o zorlukla yeniden başlar; Back/Esc sonuca döner. Menü dönüşü (ChallengeLaunch) aynı kalır.
    /// </summary>
    void InstallChangeDifficulty()
    {
        ChallengeManager challenge = ChallengeManager.Instance;
        DifficultyScreenView prefab = challenge != null && challenge.Settings != null ? challenge.Settings.difficultyScreen : null;
        end = FindObjectOfType<EndScreenView>(true);
        if (prefab == null || end == null) return;
        end.AddResultButton("Change Difficulty", OpenDifficulty);
    }

    void OpenDifficulty()
    {
        if (game == null || difficultyScreen != null && difficultyScreen.IsOpen) return;
        if (difficultyScreen == null)
        {
            // Sonuç kartının yanına (aynı canvas, en üstte); EndScreenView menü kökünde olabilir.
            difficultyScreen = Instantiate(ChallengeManager.Instance.Settings.difficultyScreen, end.Panel.transform.parent);
            difficultyScreen.name = "ChallengeDifficulty";
            difficultyScreen.transform.SetAsLastSibling();
        }
        end.Panel.Hide();
        difficultyScreen.Open(ChallengeDifficultySelection.Current, d =>
        {
            ChallengeDifficultySelection.Current = d;
            game.ReloadLevel();
        }, end.Panel.Show);
    }

    void OnDestroy()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
        if (EndScreenView.StampAnimation == (System.Func<RectTransform, CanvasGroup, IEnumerator>)Stamp) EndScreenView.StampAnimation = null;
    }

    void PlaceSeal()
    {
        EndScreenView end = FindObjectOfType<EndScreenView>(true);
        RectTransform seal = end != null ? end.Seal : null;
        if (seal == null) return;
        // Kartın sağ üst köşesinde, kenardan içeride (kâğıdın dışına taşmaz). Başlık mührün altından başlasın diye
        // kartın üst boşluğu artırılır (yalnız Challenge kartı; Adventure sonuç ekranı prefab'daki haliyle kalır).
        seal.anchorMin = seal.anchorMax = new Vector2(1f, 1f);
        seal.pivot = new Vector2(0.5f, 0.5f);
        seal.sizeDelta = new Vector2(112f, 112f);
        seal.anchoredPosition = new Vector2(-54f, -50f);
        if (seal.parent != null && seal.parent.TryGetComponent(out VerticalLayoutGroup layout))
            layout.padding.top = Mathf.Max(layout.padding.top, 92);
    }

    void OnStateChanged(GameState state)
    {
        if (state != GameState.Won && state != GameState.Lost) return;
        StartCoroutine(HideHud());
    }

    IEnumerator HideHud()
    {
        hidden.Clear();
        ChallengeHUD hud = FindObjectOfType<ChallengeHUD>();
        if (hud != null && hud.Root != null)
        {
            if (!hud.Root.TryGetComponent(out CanvasGroup hg)) hg = hud.Root.gameObject.AddComponent<CanvasGroup>();
            hidden.Add(hg);
        }
        foreach (Canvas c in FindObjectsOfType<Canvas>())
        {
            if (!c.isRootCanvas || c.GetComponentInChildren<EndScreenView>(true) != null) continue;
            if (c.GetComponent<SceneFader>() != null) continue;
            if (!c.TryGetComponent(out CanvasGroup g)) g = c.gameObject.AddComponent<CanvasGroup>();
            hidden.Add(g);
        }
        for (float t = 0f; t < HideSeconds; t += Time.unscaledDeltaTime)
        {
            foreach (CanvasGroup g in hidden) g.alpha = 1f - t / HideSeconds;
            yield return null;
        }
        foreach (CanvasGroup g in hidden) { g.alpha = 0f; g.blocksRaycasts = false; }
    }

    static IEnumerator Stamp(RectTransform target, CanvasGroup group)
    {
        target.gameObject.SetActive(true);
        group.alpha = 0f;
        for (float t = 0f; t < StampDelay; t += Time.unscaledDeltaTime) yield return null;
        for (float t = 0f; t < StampSeconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / StampSeconds);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            target.localScale = Vector3.one * Mathf.Lerp(1.22f, 1f, ease);
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(StampAngle - 5f, StampAngle, ease));
            group.alpha = Mathf.Clamp01(k * 3f) * Mathf.Lerp(1f, 0.96f, ease);   // mürekkep kâğıda oturur
            yield return null;
        }
        target.localScale = Vector3.one;
        target.localRotation = Quaternion.Euler(0f, 0f, StampAngle);
        group.alpha = 0.96f;
    }
}
