using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Kâğıt kartlardaki küçük, soluk mürekkep metinlerini okunur tutar (Sakura Reverie; şimdilik yalnız Challenge).
/// Koyu mürekkep renginde ama düşük opaklıkta (ör. UiTheme.inkFaded %45, skin.inkSoft %62) olan metinlerin
/// opaklığı minAlpha'ya çıkarılır. Renk tonu ve hiyerarşi aynı kalır; açık renkli (HUD üstü krem) metinlere dokunulmaz.
/// Görünümler rengi sonradan yeniden yazabildiği için düzeltme her karede, yalnız gerektiğinde uygulanır.
/// </summary>
public class ReverieContrast : MonoBehaviour
{
    public float minAlpha = 0.8f;
    const float DarkLuminance = 0.35f;
    const float RescanSeconds = 1f;

    readonly List<TMP_Text> texts = new List<TMP_Text>();
    float rescan;

    public static ReverieContrast Attach(GameObject root, float minAlpha)
    {
        if (!root.TryGetComponent(out ReverieContrast c)) c = root.AddComponent<ReverieContrast>();
        c.minAlpha = minAlpha;
        return c;
    }

    void LateUpdate()
    {
        if ((rescan -= Time.unscaledDeltaTime) <= 0f)
        {
            rescan = RescanSeconds;
            texts.Clear();
            GetComponentsInChildren(true, texts);
        }
        foreach (TMP_Text t in texts)
        {
            if (t == null) continue;
            Color c = t.color;
            if (c.a >= minAlpha || c.a < 0.2f) continue;
            float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            if (lum > DarkLuminance) continue;
            c.a = minAlpha;
            t.color = c;
        }
    }
}
