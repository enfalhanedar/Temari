using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Kalpler: her kalp bir sakura çiçeği. Kalp gidince çiçek solar ve hafifçe düşerek döner;
/// geri gelince (yeniden doğma) açar. Yalnızca TemariHealth.HeartsChanged olayını dinler.
/// </summary>
public class HeartsView : MonoBehaviour
{
    [SerializeField] UiTheme theme;
    [SerializeField] Image flowerTemplate;
    [Tooltip("İsteğe bağlı dolu kalp görseli (ör. Akami Heart). Boşsa temanın sakura çiçeği kullanılır.")]
    [SerializeField] Sprite heartFull;
    [Tooltip("İsteğe bağlı boş kalp görseli. Kendi görünümü olduğu için soluk tonla boyanmaz.")]
    [SerializeField] Sprite heartEmpty;

    readonly List<Image> flowers = new List<Image>();
    TemariHealth health;
    int shown = -1;

    void Start()
    {
        flowerTemplate.gameObject.SetActive(false);
        health = FindObjectOfType<TemariHealth>();
        if (health == null) { gameObject.SetActive(false); return; }
        for (int i = 0; i < health.MaxHearts; i++)
        {
            Image f = Instantiate(flowerTemplate, transform);
            f.gameObject.SetActive(true);
            flowers.Add(f);
        }
        health.HeartsChanged += OnHeartsChanged;
        OnHeartsChanged(health.Hearts);
    }

    void OnDestroy()
    {
        if (health != null) health.HeartsChanged -= OnHeartsChanged;
    }

    void OnHeartsChanged(int hearts)
    {
        for (int i = 0; i < flowers.Count; i++)
        {
            bool full = i < hearts;
            bool changed = shown >= 0 && full != (i < shown);
            if (changed && !full) StartCoroutine(Wilt(flowers[i]));
            else
            {
                SetFlower(flowers[i], full);
                if (changed) StartCoroutine(UiAnim.Punch(flowers[i].transform, theme.punchScale, theme.punchSeconds));
            }
        }
        shown = hearts;
    }

    void SetFlower(Image f, bool full)
    {
        bool custom = heartFull != null && heartEmpty != null;
        f.sprite = custom ? (full ? heartFull : heartEmpty) : (full ? theme.petalFull : theme.petalEmpty);
        f.color = full || custom ? Color.white : theme.inkFaded;
        f.rectTransform.localRotation = Quaternion.identity;
        f.rectTransform.localScale = Vector3.one;
    }

    /// <summary>Kaybedilen kalp: çiçek döner, küçülür ve soluk hâline geçer.</summary>
    IEnumerator Wilt(Image f)
    {
        const float seconds = 0.45f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / seconds);
            f.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -80f * k);
            f.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.7f, k);
            f.color = Color.Lerp(Color.white, theme.vermilion, Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        SetFlower(f, false);
    }
}
