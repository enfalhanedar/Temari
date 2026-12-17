using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pause menüsüne "Controls" ekranı ekler (çalışma anında; paylaşılan GameMenus prefab'ı değişmez).
/// Pause kartının kopyasından kurulur, böylece başlık, ayraç, buton ve kart görünümü aynıdır.
/// Satırlar TutorialContent.controls'tan gelir: tuş kapakları + eylem.
/// </summary>
public static class ControlsReferencePanel
{
    public static void Install(PauseMenuView pause, TutorialContent content, UiTheme theme)
    {
        if (pause == null || content == null || theme == null || content.controls.Count == 0) return;
        if (pause.GetComponent<ControlsReferenceMarker>() != null) return;
        pause.gameObject.AddComponent<ControlsReferenceMarker>();

        MenuPanel pausePanel = pause.Panel;
        GameObject source = pausePanel.gameObject;
        bool wasActive = source.activeSelf;
        source.SetActive(false);                                       // kopya kapalı doğsun (Awake açılınca çalışır)
        GameObject clone = Object.Instantiate(source, source.transform.parent);
        source.SetActive(wasActive);
        clone.name = "Controls";
        var panel = clone.GetComponent<MenuPanel>();

        // Kart içeriği: başlık ve ayraç kalır, butonlardan biri Back olur, diğerleri silinir.
        Transform card = clone.GetComponentInChildren<VerticalLayoutGroup>(true).transform;
        InkButton back = null;
        foreach (InkButton b in card.GetComponentsInChildren<InkButton>(true))
        {
            if (back == null) { back = b; continue; }
            b.gameObject.SetActive(false);
            Object.Destroy(b.gameObject);
        }
        TMP_Text title = card.GetComponentInChildren<TMP_Text>(true);
        if (title != null && (back == null || !title.transform.IsChildOf(back.transform))) title.text = content.controlsTitle;
        if (back == null) return;
        back.name = "BackButton";
        back.Label.text = "Back";
        panel.SetFirstSelected(back.gameObject);

        int index = back.transform.GetSiblingIndex();
        foreach (TutorialControl c in content.controls)
        {
            RectTransform row = TutorialUi.Row("Control " + c.action, (RectTransform)card, 18f, TextAnchor.MiddleLeft);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;
            RectTransform keys = TutorialUi.Row("Keys", row, 6f, TextAnchor.MiddleRight);
            keys.gameObject.AddComponent<LayoutElement>().preferredWidth = 230f;
            TutorialUi.KeyLine(theme, keys, c.keys, 20f, theme.inkFaded, TextAnchor.MiddleRight);
            TutorialUi.Label("Action", row, c.action, 22f, theme.ink, theme.bodyFont, FontStyles.Normal);
            row.SetSiblingIndex(index++);
        }

        GameManager game = GameManager.Instance;
        back.Button.onClick.AddListener(() =>
        {
            panel.Hide();
            if (game != null && game.IsPaused) pausePanel.Show();
        });
        pause.AddButton("Controls", () => { pausePanel.Hide(); panel.Show(); });
        if (game != null) game.PauseChanged += paused => { if (!paused && panel != null) panel.Hide(); };
    }
}

/// <summary>Controls ekranının bir kez kurulduğunu işaretler.</summary>
public class ControlsReferenceMarker : MonoBehaviour { }
