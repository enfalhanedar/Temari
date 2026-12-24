using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adventure kontrolleri (Challenge'daki ortak öğretici bileşenleriyle; sahne değişmez, GameMenus prefab'ına eklenir):
/// - Pause menüsüne "Controls" ekranı (ControlsReferencePanel, content.controls).
/// - introScenes içindeki sahnelerde (Level01) ilk girişte kontroller kartı (TutorialDirector giriş kartı): açıkken süre
///   durur, Enter ile kapanır, profil başına bir kez (TutorialProgress, content.profileId). İpucu ve hedef kartı yok.
/// Challenge oturumunda hiçbir şey yapmaz: arena kendi içeriğini ChallengeTutorial ile kurar.
/// İçerik boşsa bileşen hiçbir şey yapmaz (davranış eskisi gibi).
/// </summary>
public class AdventureTutorial : MonoBehaviour
{
    [Tooltip("Adventure kontrolleri ve giriş kartı metni. Boşsa hiçbir şey kurulmaz.")]
    [SerializeField] TutorialContent content;
    [SerializeField] UiTheme theme;
    [Tooltip("Giriş kartının gösterildiği sahneler (ör. Level01_Kitchen). Diğer sahnelerde yalnız pause › Controls.")]
    [SerializeField] string[] introScenes = { "Level01_Kitchen" };

    void Start()
    {
        if (content == null || theme == null || ChallengeManager.Instance != null) return;
        ControlsReferencePanel.Install(FindObjectOfType<PauseMenuView>(true), content, theme);
        if (!content.showIntro || System.Array.IndexOf(introScenes, SceneManager.GetActiveScene().name) < 0) return;
        if (TutorialDirector.Instance != null) return;

        TemariController player = FindObjectOfType<TemariController>();
        var go = new GameObject("AdventureTutorial");
        go.transform.SetParent(transform, false);
        go.AddComponent<TutorialDirector>().Bind(content, player != null ? player.transform : null, theme);
    }
}
