using TMPro;
using UnityEngine;

/// <summary>
/// Kalan süre (m:ss), kâğıt bir rozetin içinde. Son saniyelerde vermilyona döner ve her saniye nabız gibi atar.
/// GameManager.TimeLeft'i okur; oyun mantığına dokunmaz.
/// </summary>
public class TimerView : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    [SerializeField] TMP_Text label;

    int lastSecond = -1;

    void Update()
    {
        GameManager game = GameManager.Instance;
        if (game == null) return;
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, game.TimeLeft));
        if (seconds == lastSecond) return;
        lastSecond = seconds;
        // Rakamlar sabit genişlikte: saniye değişince yazı sağa sola kaymaz (iki nokta dar kalır).
        label.text = $"<mspace=0.58em>{seconds / 60}</mspace>:<mspace=0.58em>{seconds % 60:00}</mspace>";
        bool warning = game.TimeLeft <= theme.timerWarningSeconds && game.State == GameState.Playing;
        label.color = warning ? theme.vermilion : theme.ink;
        if (warning && seconds > 0) StartCoroutine(UiAnim.Punch(transform, theme.punchScale, theme.punchSeconds));
    }
}
