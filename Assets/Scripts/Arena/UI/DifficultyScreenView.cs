using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Challenge zorluk ekranı (Sakura Reverie): solda Easy, Normal, Hard, Impossible; sağda fare altındaki ya da klavyeyle
/// seçili preset'in gerçek değerleri (süre, kalp, hedef puan, Wasabi sayısı, açıklama); altta Back. Esc de geri döner.
/// Hem tam oyunun ana menüsü (ChallengeMenuEntry: seçim arenayı açar) hem SE417 menüsü (SE417MainMenuView: seçim
/// kaydedilip menüye dönülür) aynı prefab'ı kullanır: Assets/Prefabs/Arena/UI/DifficultyScreen.prefab.
/// </summary>
public class DifficultyScreenView : MonoBehaviour
{
    [SerializeField] ChallengeSettings challenge;
    [SerializeField] UiSkin skin;
    [SerializeField] MenuPanel panel;

    [Header("Butonlar")]
    [SerializeField] InkButton[] buttons = new InkButton[4];
    [Tooltip("Kayıtlı zorluğu gösteren küçük işaretler (butonlarla aynı sıra).")]
    [SerializeField] GameObject[] currentMarks = new GameObject[4];
    [SerializeField] InkButton back;
    [SerializeField] TMP_Text footer;

    [Header("İstatistik kartı")]
    [SerializeField] CanvasGroup stats;
    [SerializeField] TMP_Text statName;
    [SerializeField] TMP_Text statTime;
    [SerializeField] Image[] hearts;
    [SerializeField] TMP_Text statGoal;
    [SerializeField] TMP_Text statWasabi;
    [SerializeField] TMP_Text statDescription;

    Action<ChallengeDifficulty> chosen;
    Action closed;
    int shown = -1;
    bool initialized;
    Coroutine fade;

    public bool IsOpen => panel != null && panel.IsOpen;

    void Init()
    {
        if (initialized) return;
        initialized = true;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            var d = (ChallengeDifficulty)i;
            ChallengeDifficultyPreset p = Preset(d);
            buttons[i].Label.text = p != null ? p.displayName : d.ToString();
            buttons[i].Button.onClick.AddListener(() => chosen?.Invoke(d));
        }
        if (back != null) back.Button.onClick.AddListener(Close);
    }

    /// <summary>Ekranı açar. onChosen bir zorluk seçilince, onClosed Back/Esc ile kapanınca çağrılır.</summary>
    public void Open(ChallengeDifficulty current, Action<ChallengeDifficulty> onChosen, Action onClosed, string footerText = null)
    {
        Init();
        chosen = onChosen;
        closed = onClosed;
        int c = (int)current;
        for (int i = 0; i < currentMarks.Length; i++)
            if (currentMarks[i] != null) currentMarks[i].SetActive(i == c);
        if (footer != null && footerText != null) footer.text = footerText;
        if (buttons[c] != null) panel.SetFirstSelected(buttons[c].gameObject);
        shown = -1;
        ShowStats(c, false);
        panel.Show();
    }

    public void Close()
    {
        if (!IsOpen) return;
        panel.Hide();
        Action callback = closed;
        closed = null;
        chosen = null;
        callback?.Invoke();
    }

    void Update()
    {
        if (!IsOpen) return;
        if (TemariInput.PausePressed) { Close(); return; }
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] != null && buttons[i].gameObject == selected) { ShowStats(i, true); return; }
    }

    ChallengeDifficultyPreset Preset(ChallengeDifficulty d) => challenge != null ? challenge.Get(d) : null;

    void ShowStats(int index, bool animate)
    {
        if (index == shown) return;
        shown = index;
        ChallengeDifficultyPreset p = Preset((ChallengeDifficulty)index);
        if (p == null) return;

        if (statName != null) statName.text = p.displayName;
        if (statTime != null)
        {
            int seconds = Mathf.RoundToInt(p.timeLimit);
            statTime.text = $"{seconds / 60}:{seconds % 60:00}";
        }
        if (hearts != null)
        {
            int max = MaxHearts();
            for (int i = 0; i < hearts.Length; i++)
            {
                if (hearts[i] == null) continue;
                hearts[i].gameObject.SetActive(i < max);
                bool full = i < p.hearts;
                if (skin != null) hearts[i].sprite = full ? skin.blossom : skin.blossomEmpty;
                hearts[i].color = full ? Color.white : new Color(1f, 1f, 1f, 0.55f);
            }
        }
        if (statGoal != null) statGoal.text = $"{p.targetScore} points";
        if (statWasabi != null)
            statWasabi.text = $"{p.maxWasabi}<size=72%>  ·  {p.wasabiSpeed.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}× speed</size>";
        if (statDescription != null) statDescription.text = p.description;

        if (!animate || stats == null || !isActiveAndEnabled) return;
        if (fade != null) StopCoroutine(fade);
        fade = StartCoroutine(Fade());
    }

    int MaxHearts()
    {
        int max = 0;
        for (int i = 0; i < 4; i++)
        {
            ChallengeDifficultyPreset p = Preset((ChallengeDifficulty)i);
            if (p != null) max = Mathf.Max(max, p.hearts);
        }
        return hearts != null ? Mathf.Min(max, hearts.Length) : max;
    }

    IEnumerator Fade()
    {
        float seconds = skin != null ? skin.statsFadeSeconds : 0.18f;
        RectTransform rt = (RectTransform)stats.transform;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            stats.alpha = Mathf.Lerp(0.35f, 1f, k);
            rt.localScale = Vector3.one * Mathf.Lerp(0.985f, 1f, k);
            yield return null;
        }
        stats.alpha = 1f;
        rt.localScale = Vector3.one;
        fade = null;
    }
}
