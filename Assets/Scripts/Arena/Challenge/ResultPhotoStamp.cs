using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sonuç kartının yanında, o anın fotoğrafını taşıyan posta pulu (yalnız Challenge). Yalnız görünüm.
/// - Fotoğraf: oyun kamerası bir kareliğine Temari'ye yaklaştırılıp küçük bir RenderTexture'a çizilir ve geri konur; böylece
///   ışık ve görüntü efektleri oyundakiyle aynıdır. Arayüz fotoğrafa girmez.
/// - Pul hafif çapraz durur, kartın kenarına biner; damga ardından basılır.
/// ChallengeResultsPanel kurar. Ayarlar ResultPhotoSettings'tedir.
/// </summary>
public class ResultPhotoStamp : MonoBehaviour
{
    ResultPhotoSettings settings;
    RectTransform postmark;
    CanvasGroup group, postmarkGroup;
    RawImage photo;
    TMP_Text caption;
    RenderTexture texture;

    public static ResultPhotoStamp Create(ResultPhotoSettings settings, UiSkin skin, RectTransform card)
    {
        if (settings == null || settings.stampPaper == null) return null;
        var center = new Vector2(0.5f, 0.5f);
        RectTransform rt = ReverieUi.Rect("PhotoStamp", card, center, center, settings.stampPosition, settings.stampSize);
        var stamp = rt.gameObject.AddComponent<ResultPhotoStamp>();
        ReverieUi.Ignore(stamp);
        stamp.settings = settings;
        stamp.group = rt.gameObject.AddComponent<CanvasGroup>();
        stamp.group.blocksRaycasts = stamp.group.interactable = false;

        Image paper = ReverieUi.Img("Paper", rt, settings.stampPaper, Color.white);
        paper.preserveAspect = false;
        ReverieUi.Stretch(paper.rectTransform);
        var shadow = paper.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.12f, 0.07f, 0.05f, 0.35f);
        shadow.effectDistance = new Vector2(5f, -7f);

        stamp.photo = new GameObject("Photo", typeof(RectTransform)).AddComponent<RawImage>();
        stamp.photo.raycastTarget = false;
        RectTransform pr = stamp.photo.rectTransform;
        pr.SetParent(rt, false);
        pr.anchorMin = Vector2.zero; pr.anchorMax = Vector2.one;
        Vector4 inset = settings.photoInset;
        pr.offsetMin = new Vector2(inset.x, inset.w); pr.offsetMax = new Vector2(-inset.z, -inset.y);

        TMP_Text name = ReverieUi.Label(skin, "Name", rt, "TEMARI", 23f, skin.ink, true);
        name.characterSpacing = 6f;
        Footer(name.rectTransform, inset);
        stamp.caption = ReverieUi.Label(skin, "Caption", rt, "", 15f, skin.vermilion, false, TextAlignmentOptions.MidlineRight);
        stamp.caption.fontStyle = FontStyles.Bold;
        stamp.caption.characterSpacing = 4f;
        Footer(stamp.caption.rectTransform, inset);

        if (settings.postmark != null)
        {
            Image mark = ReverieUi.Img("Postmark", rt, settings.postmark, skin.vermilion);
            stamp.postmark = mark.rectTransform;
            stamp.postmark.sizeDelta = settings.postmarkSize;
            stamp.postmark.anchoredPosition = settings.postmarkPosition;
            stamp.postmarkGroup = mark.gameObject.AddComponent<CanvasGroup>();
        }
        rt.gameObject.SetActive(false);
        return stamp;
    }

    static void Footer(RectTransform rt, Vector4 inset)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(1f, 0f);
        rt.offsetMin = new Vector2(inset.x + 4f, 16f); rt.offsetMax = new Vector2(-inset.z - 4f, inset.w - 5f);
    }

    /// <summary>Fotoğrafı çeker ve pulu gizli olarak hazırlar; Reveal ile belirir. Çekilemezse false.</summary>
    public bool Capture(Transform subject, string captionText)
    {
        gameObject.SetActive(false);
        Camera cam = Camera.main;
        if (cam == null || subject == null) return false;
        if (texture == null)
            texture = new RenderTexture(Mathf.Max(16, settings.resolution.x), Mathf.Max(16, settings.resolution.y), 24) { name = "ResultPhoto" };

        Transform t = cam.transform;
        Vector3 oldPosition = t.position;
        Quaternion oldRotation = t.rotation;
        float oldFov = cam.fieldOfView;
        RenderTexture oldTarget = cam.targetTexture;
        try
        {
            Vector3 look = subject.position + Vector3.up * settings.lookOffset;
            Vector3 dir = Direction(oldPosition - look, t.forward);
            t.position = look + dir * ClearDistance(look, dir, subject);
            t.rotation = Quaternion.LookRotation(-dir, Vector3.up);
            cam.fieldOfView = settings.fieldOfView;
            cam.targetTexture = texture;
            cam.Render();
        }
        finally
        {
            cam.targetTexture = oldTarget;
            cam.fieldOfView = oldFov;
            t.SetPositionAndRotation(oldPosition, oldRotation);
        }
        photo.texture = texture;
        caption.text = captionText;
        return true;
    }

    Vector3 Direction(Vector3 toCamera, Vector3 forward)
    {
        var flat = new Vector3(toCamera.x, 0f, toCamera.z);
        if (flat.sqrMagnitude < 1e-4f) flat = new Vector3(-forward.x, 0f, -forward.z);
        if (flat.sqrMagnitude < 1e-4f) flat = Vector3.back;
        float pitch = Mathf.Atan2(toCamera.y, new Vector2(toCamera.x, toCamera.z).magnitude) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(pitch, settings.elevation.x, settings.elevation.y) * Mathf.Deg2Rad;
        return flat.normalized * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);
    }

    /// <summary>Temari ile kamera arasındaki en yakın engelin önünde kalan uzaklık.</summary>
    float ClearDistance(Vector3 from, Vector3 dir, Transform subject)
    {
        float distance = settings.distance;
        foreach (RaycastHit hit in Physics.SphereCastAll(from, 0.2f, dir, settings.distance, ~0, QueryTriggerInteraction.Ignore))
            if (hit.distance > 0f && !hit.transform.IsChildOf(subject)) distance = Mathf.Min(distance, hit.distance);
        return Mathf.Max(distance, settings.distance * 0.4f);
    }

    public IEnumerator Reveal()
    {
        group.alpha = 0f;
        if (postmarkGroup != null) postmarkGroup.alpha = 0f;
        gameObject.SetActive(true);
        for (float t = 0f; t < settings.delay; t += Time.unscaledDeltaTime) yield return null;
        yield return Press((RectTransform)transform, group, settings.stampSeconds, settings.stampAngle, 1.25f, 1f);
        if (postmark == null) yield break;
        for (float t = 0f; t < settings.postmarkDelay; t += Time.unscaledDeltaTime) yield return null;
        yield return Press(postmark, postmarkGroup, settings.postmarkSeconds, settings.postmarkAngle, 1.4f, settings.postmarkAlpha);
    }

    static IEnumerator Press(RectTransform rt, CanvasGroup g, float seconds, float angle, float fromScale, float alpha)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / seconds), ease = 1f - Mathf.Pow(1f - k, 3f);
            rt.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, ease);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(angle + 8f, angle, ease));
            g.alpha = Mathf.Clamp01(k * 3f) * alpha;
            yield return null;
        }
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);
        g.alpha = alpha;
    }

    void OnDestroy()
    {
        if (texture == null) return;
        texture.Release();
        Destroy(texture);
    }
}
