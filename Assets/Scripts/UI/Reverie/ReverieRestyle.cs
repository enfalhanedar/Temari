using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mevcut washi kartlarını çalışma anında Sakura Reverie kâğıdına çevirir: UiTheme.paperPanel kullanan her Image
/// skin.card (organik kenarlı washi) ve üstünde lif dokusu olur. Yerleşim, metin ve butonlar değişmez.
/// Yalnız çağıran level'de etkilidir (şimdilik Challenge); prefab'lar ve Adventure aynı kalır.
/// </summary>
public static class ReverieRestyle
{
    public static int Apply(Transform root, UiTheme theme, UiSkin skin)
    {
        if (root == null || theme == null || skin == null || theme.paperPanel == null || skin.card == null) return 0;
        Canvas.ForceUpdateCanvases();
        int count = 0;
        foreach (Image img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite != theme.paperPanel) continue;
            Vector2 size = img.rectTransform.rect.size;
            float small = Mathf.Min(size.x, size.y);
            img.sprite = skin.card;
            img.type = Image.Type.Sliced;
            // Küçük kartlarda (ipucu, hedef, fiş) kenar inceltilir; büyük menü kartlarında tam kenar.
            img.pixelsPerUnitMultiplier = small <= 1f ? 2f : small < 260f ? 2.2f : small < 520f ? 1.6f : 1.2f;
            img.color = Color.white;
            if (skin.paperGrain != null && img.transform.Find("Grain") == null)
            {
                Image grain = ReverieUi.Img("Grain", img.transform, skin.paperGrain, new Color(1f, 1f, 1f, 0.5f), Image.Type.Tiled);
                ReverieUi.Ignore(grain);
                ReverieUi.Stretch(grain.rectTransform, 14f);
                grain.transform.SetAsFirstSibling();
            }
            count++;
        }
        return count;
    }
}
