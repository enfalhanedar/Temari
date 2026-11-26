using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Açılıp kapanan menü paneli: yumuşak belirme ve hafif yukarı kayma; açılınca ilk butonu seçer
/// (klavyeyle gezilebilsin). Oyun durmuşken de çalışır.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class MenuPanel : MonoBehaviour
{
    [SerializeField] RectTransform content;
    [SerializeField] GameObject firstSelected;
    [SerializeField] float seconds = 0.2f;

    CanvasGroup group;
    Coroutine running;
    bool initialized;
    Vector2 contentBase;      // içeriğin prefab'daki yeri; kayma animasyonu buna göre yapılır

    public bool IsOpen { get; private set; }

    void Awake() => Init();

    /// <summary>
    /// Her panel kapalı başlar (prefab'da açık kaydedilmiş olsa bile); yalnızca Show ile açılır.
    /// Init bir kez çalışır: Show'un içinden erken çağrılsa da Unity'nin sonraki Awake'i onu tekrar kapatmaz.
    /// </summary>
    void Init()
    {
        if (initialized) return;
        initialized = true;
        group = GetComponent<CanvasGroup>();
        if (content != null) contentBase = content.anchoredPosition;
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        if (!IsOpen) gameObject.SetActive(false);
    }

    /// <summary>Açılınca seçilecek buton (ör. sonuç ekranında duruma göre değişir).</summary>
    public void SetFirstSelected(GameObject target) => firstSelected = target;

    public void Show()
    {
        IsOpen = true;
        Init();
        gameObject.SetActive(true);
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Animate(1f));
        if (EventSystem.current != null && firstSelected != null && firstSelected.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(firstSelected);
    }

    public void Hide(bool instant = false)
    {
        IsOpen = false;
        Init();
        if (running != null) StopCoroutine(running);
        if (instant || !gameObject.activeInHierarchy) { group.alpha = 0f; gameObject.SetActive(false); return; }
        running = StartCoroutine(Animate(0f));
    }

    IEnumerator Animate(float to)
    {
        group.interactable = to > 0f;
        group.blocksRaycasts = to > 0f;
        float from = group.alpha;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            group.alpha = Mathf.Lerp(from, to, k);
            if (content != null) content.anchoredPosition = contentBase + new Vector2(0f, Mathf.Lerp(-24f, 0f, group.alpha));
            yield return null;
        }
        group.alpha = to;
        if (content != null) content.anchoredPosition = contentBase;
        if (to <= 0f) gameObject.SetActive(false);
    }
}
