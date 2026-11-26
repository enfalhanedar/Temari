using System.Collections;
using UnityEngine;

/// <summary>
/// Arayüzün küçük animasyonları. Ölçeksiz zamanla çalışır: oyun duraklatılınca (Time.timeScale = 0)
/// da oynar. Coroutine'ler çağıran bileşen üzerinde başlar.
/// </summary>
public static class UiAnim
{
    /// <summary>Kısa büyüyüp eski boyutuna dönme.</summary>
    public static IEnumerator Punch(Transform target, float scale, float seconds)
    {
        Vector3 baseScale = Vector3.one;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Sin(Mathf.Clamp01(t / seconds) * Mathf.PI);
            target.localScale = baseScale * Mathf.Lerp(1f, scale, k);
            yield return null;
        }
        target.localScale = baseScale;
    }

    /// <summary>Mühür vurma: büyük ve saydam başlar, hafif geri sekerek yerine oturur.</summary>
    public static IEnumerator Stamp(RectTransform target, CanvasGroup group, float seconds, float angle)
    {
        target.gameObject.SetActive(true);
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / seconds);
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            float overshoot = Mathf.Sin(k * Mathf.PI) * 0.08f;
            target.localScale = Vector3.one * (Mathf.Lerp(1.9f, 1f, ease) - overshoot);
            target.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(angle - 14f, angle, ease));
            group.alpha = Mathf.Clamp01(k * 2.5f);
            yield return null;
        }
        target.localScale = Vector3.one;
        target.localRotation = Quaternion.Euler(0f, 0f, angle);
        group.alpha = 1f;
    }

    /// <summary>Kısa titreme (mühür vurulunca kâğıt sarsılır).</summary>
    public static IEnumerator Shake(RectTransform target, float strength, float seconds)
    {
        Vector2 basePos = target.anchoredPosition;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float fade = 1f - Mathf.Clamp01(t / seconds);
            target.anchoredPosition = basePos + Random.insideUnitCircle * strength * fade;
            yield return null;
        }
        target.anchoredPosition = basePos;
    }
}
