using UnityEngine;

/// <summary>
/// Geçici yazı ekranı: süre, Start, kazandın/kaybettin. Gerçek HUD gelince silinir.
/// GameManager objesine eklenir.
/// </summary>
public class GameStateTextUI : MonoBehaviour
{
    GUIStyle style;

    void OnGUI()
    {
        GameManager game = GameManager.Instance;
        if (game == null) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 32, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
        }

        GUI.Label(new Rect(0, 10, Screen.width, 40), "Sure: " + Mathf.CeilToInt(game.TimeLeft), style);

        string message = null;
        if (game.State == GameState.Ready) message = "Baslamak icin ENTER";
        else if (game.State == GameState.Won) message = WonMessage(game.Outcome);
        else if (game.State == GameState.Lost)
            message = (game.TimeLeft <= 0f ? "Sure bitti!" : "Kalpler bitti!") + "\nTekrar icin ENTER";

        if (message != null)
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height), message, style);
    }

    static string WonMessage(LevelOutcome outcome)
    {
        switch (outcome)
        {
            case LevelOutcome.NextLevel:
                return "ORDER SERVED!\nSiradaki level yukleniyor...";
            case LevelOutcome.NextLevelNotReady:
                return "ORDER SERVED!\nLevel tamamlandi. Siradaki level yakinda!\nTekrar icin ENTER";
            default:
                return "DEMO COMPLETED!\nOynadigin icin tesekkurler\nBastan baslamak icin ENTER";
        }
    }
}