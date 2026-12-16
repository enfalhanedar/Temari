using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Sahne geçişi: ekran sıcak bir mürekkep rengine kararır, yeni sahne yüklenir, sonra aydınlanır.
/// İlk kullanımda kendini oluşturur ve sahneler arasında yaşar. Geçiş sürerken yeni yükleme isteği yok sayılır
/// (ör. Enter ve buton aynı anda basılırsa sahne iki kez yüklenmez). Oyun durmuşken de çalışır.
/// </summary>
public class SceneFader : MonoBehaviour
{
    const float FadeSeconds = 0.35f;
    static readonly Color InkColor = new Color(0.11f, 0.09f, 0.07f);

    static SceneFader instance;
    CanvasGroup group;
    bool busy;

    /// <summary>Bir geçiş sürüyor mu?</summary>
    public static bool IsLoading => instance != null && instance.busy;

    public static void Load(string sceneName) => Begin(() => SceneManager.LoadScene(sceneName));
    public static void Load(int buildIndex) => Begin(() => SceneManager.LoadScene(buildIndex));

#if UNITY_EDITOR
    /// <summary>Yalnız editör: Build Settings'te olmayan bir sahneyi yolundan yükler (ör. SE417 arenası testte).</summary>
    public static void LoadEditorScene(string path) => Begin(() =>
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single)));
#endif

    static void Begin(Action load)
    {
        if (instance == null) Create();
        if (instance.busy) return;
        instance.StartCoroutine(instance.Run(load));
    }

    static void Create()
    {
        var go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<SceneFader>();
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
        var image = new GameObject("Ink", typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(go.transform, false);
        image.color = InkColor;
        var rt = image.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    IEnumerator Run(Action load)
    {
        busy = true;
        group.blocksRaycasts = true;
        yield return Fade(0f, 1f);
        load();
        yield return null;                       // yeni sahne bu karenin sonunda yüklenir
        yield return null;
        yield return Fade(1f, 0f);
        group.blocksRaycasts = false;
        busy = false;
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / FadeSeconds));
            yield return null;
        }
        group.alpha = to;
    }
}
