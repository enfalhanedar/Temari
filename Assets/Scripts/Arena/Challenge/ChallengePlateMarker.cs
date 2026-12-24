using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Challenge'a özel varış işareti: tabak açılınca (GoalsMet) kale servis tabağının üstünde küçük fildişi-altın bir tabak
/// rozeti ve metre cinsinden uzaklık gösterir. Ekran arayüzünde çizildiği için engellerin arkasından da görünür.
/// Tabak ekran dışındaysa (kameranın arkası dahil) rozet ekran kenarına iner ve altın bir ok tabağın yönünü gösterir.
/// Mevcut HUD öğelerinin (kartlar, süre, kalpler, yetenekler, yardım, ipuçları) üstüne binmemek için onlardan kaçar.
/// Pause ve sonuç ekranında gizlenir. Yalnız ChallengeHUD kurar; oyun mantığına ve Adventure'a dokunmaz.
/// </summary>
public class ChallengePlateMarker : MonoBehaviour
{
    [Tooltip("İşaretin tabak collider'ının üst yüzeyinden yüksekliği (m).")]
    [SerializeField] float heightAboveTop = 0.6f;
    [Tooltip("Rozet çapı (HUD referans birimi; 1920×1080 ölçeğinde piksel).")]
    [SerializeField] float badgeSize = 72f;
    [Tooltip("Ekran kenarından içeride kalınacak pay (ok ve uzaklık etiketi sığsın diye).")]
    [SerializeField] float edgeInset = 108f;
    [Tooltip("HUD öğeleriyle işaret arasında bırakılacak boşluk.")]
    [SerializeField] float hudGap = 10f;
    [SerializeField] float fadeSeconds = 0.3f;
    [Tooltip("Kesintili yer değişimlerinin (HUD'dan kaçış, ekran içi/kenar geçişi, kameranın arkasına dönüş) yumuşama hızı (1/s). " +
             "Kamera takibi yumuşatılmaz; yalnız ani sıçramalar kare hızından bağımsız olarak söner.")]
    [SerializeField] float smoothing = 16f;
    [Tooltip("Ekran içi ↔ ekran kenarı geçişi için eşik payı (HUD birimi); sınırda gidip gelmeyi önler.")]
    [SerializeField] float modeHysteresis = 24f;
    [Tooltip("HUD'dan kaçarken önceki tarafta kalma payı (HUD birimi); iki boşluk arasında gidip gelmeyi önler.")]
    [SerializeField] float sideHysteresis = 48f;
    [Tooltip("Kök canvas listesinin yenilenme aralığı (s); her karede sahne taraması yapılmaz.")]
    [SerializeField] float canvasRefreshSeconds = 1f;
    [Tooltip("Hedef konumun takip hareketinden bu kadar (HUD birimi) fazla tek karelik değişimi sıçrama sayılır ve yumuşatılır.")]
    [SerializeField] float jumpTolerance = 24f;
    [Tooltip("Ekran kenarındaki işaretin gecikmesiz izleyebileceği en yüksek kayma hızı (HUD birimi/s); üstü yumuşatılır.")]
    [SerializeField] float edgeFollowSpeed = 6000f;
    [Tooltip("Okun yönündeki bu açıdan (derece) büyük tek karelik değişimler (ör. kameranın arkasına geçiş) yumuşatılır.")]
    [SerializeField] float arrowSnapDegrees = 25f;

    RectTransform root, marker, badge, chip, pointer, arrow;
    TMP_Text distanceText;
    CanvasGroup group;
    ChallengeManager challenge;
    ServingPlate plate;
    Collider plateCollider;
    Transform player;
    Camera cam;
    bool open;
    float fade;
    int shownMeters = -1;
    readonly List<Rect> obstacles = new List<Rect>();
    readonly List<Rect> inflated = new List<Rect>();
    readonly Vector3[] corners = new Vector3[4];
    readonly List<Canvas> canvases = new List<Canvas>();
    float canvasRefreshAt = -1f;

    // Yumuşatma durumu (HUD birimi, merkez orijinli).
    bool hasShown, wasOnScreen, wasBehind;
    Vector2 shownPos, prevAnchor, prevDesired, avoidOffset, chipOffset, lastChipTarget;
    float arrowOffset, lastArrowAngle;

    /// <summary>ChallengeHUD kökü altında işareti kurar (tabak açılana kadar gizli).</summary>
    public void Build(RectTransform hudRoot, UiSkin skin, UiTheme theme, ChallengeManager manager)
    {
        root = hudRoot;
        challenge = manager;
        plate = FindObjectOfType<ServingPlate>();
        plateCollider = plate != null ? plate.GetComponent<Collider>() : null;
        TemariController temari = FindObjectOfType<TemariController>();
        player = temari != null ? temari.transform : null;
        if (plate == null || root == null) { enabled = false; return; }

        Color ivory = skin != null ? skin.cream : theme.paper;
        Color gold = skin != null ? skin.gold : new Color(0.86f, 0.66f, 0.3f);
        Color deepGold = Color.Lerp(gold, skin != null ? skin.ink : theme.ink, 0.28f);
        Color ink = skin != null ? skin.ink : theme.ink;

        marker = new GameObject("PlateMarker", typeof(RectTransform)).GetComponent<RectTransform>();
        marker.SetParent(root, false);
        marker.SetAsFirstSibling(); // HUD kartları her zaman işaretin üstünde kalır.
        marker.anchorMin = marker.anchorMax = marker.pivot = new Vector2(0.5f, 0.5f);
        marker.sizeDelta = Vector2.zero;
        group = marker.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false; group.interactable = false; group.alpha = 0f;

        // Ok (yalnız ekran dışında): altın üçgen, rozetin çevresinde tabağın yönünde döner.
        arrow = Img("Arrow", marker, skin != null ? skin.iconPlay : null, gold, new Vector2(39f, 39f));
        Outline arrowEdge = arrow.gameObject.AddComponent<Outline>(); // açık ve koyu zeminde okunur
        arrowEdge.effectColor = new Color(ink.r, ink.g, ink.b, 0.7f); arrowEdge.effectDistance = new Vector2(1.6f, -1.6f);
        // İşaretçi (yalnız ekranda): rozetin altından tabağa bakan küçük altın elmas.
        pointer = Img("Pointer", marker, null, gold, new Vector2(16f, 16f));
        pointer.localRotation = Quaternion.Euler(0f, 0f, 45f);

        // Rozet: fildişi disk, altın halka, altın tabak (cloche) simgesi.
        badge = new GameObject("Badge", typeof(RectTransform)).GetComponent<RectTransform>();
        badge.SetParent(marker, false);
        badge.sizeDelta = new Vector2(badgeSize, badgeSize);
        Image disc = Img("Disc", badge, skin != null ? skin.mapNode : null, ivory, new Vector2(badgeSize, badgeSize)).GetComponent<Image>();
        Shadow s = disc.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.35f); s.effectDistance = new Vector2(1.5f, -2.5f);
        Img("Ring", badge, skin != null ? skin.mapRing : null, gold, new Vector2(badgeSize, badgeSize));
        Img("Plate", badge, skin != null ? skin.iconPlate : null, deepGold, new Vector2(badgeSize * 0.62f, badgeSize * 0.62f));

        // Uzaklık çipi: fildişi washi plaket, mürekkep rakamlar ("42 m").
        chip = new GameObject("Distance", typeof(RectTransform)).GetComponent<RectTransform>();
        chip.SetParent(marker, false);
        Image plaque = chip.gameObject.AddComponent<Image>();
        plaque.raycastTarget = false;
        if (skin != null && skin.plaque != null) { plaque.sprite = skin.plaque; plaque.type = Image.Type.Sliced; plaque.pixelsPerUnitMultiplier = 4f; }
        plaque.color = new Color(ivory.r, ivory.g, ivory.b, 0.94f);
        Shadow cs = chip.gameObject.AddComponent<Shadow>();
        cs.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.25f); cs.effectDistance = new Vector2(1f, -2f);
        distanceText = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        distanceText.rectTransform.SetParent(chip, false);
        distanceText.rectTransform.anchorMin = Vector2.zero; distanceText.rectTransform.anchorMax = Vector2.one;
        distanceText.rectTransform.offsetMin = distanceText.rectTransform.offsetMax = Vector2.zero;
        TMP_FontAsset font = skin != null && skin.bodyFont != null ? skin.bodyFont : theme.bodyFont;
        if (font != null) distanceText.font = font;
        distanceText.fontSize = 22f; distanceText.fontStyle = FontStyles.Bold; distanceText.color = ink;
        distanceText.alignment = TextAlignmentOptions.Center; distanceText.enableWordWrapping = false; distanceText.raycastTarget = false;
        chip.sizeDelta = new Vector2(84f, 34f);

        marker.gameObject.SetActive(false);
        challenge.GoalsMet += OnGoalsMet;
    }

    static RectTransform Img(string name, Transform parent, Sprite sprite, Color color, Vector2 size)
    {
        Image img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.rectTransform.SetParent(parent, false);
        img.sprite = sprite; img.color = color; img.raycastTarget = false; img.preserveAspect = sprite != null;
        img.rectTransform.sizeDelta = size;
        return img.rectTransform;
    }

    void OnDestroy()
    {
        if (challenge != null) challenge.GoalsMet -= OnGoalsMet;
    }

    void OnGoalsMet()
    {
        if (open || marker == null) return;
        open = true;
        fade = 0f;
        hasShown = false;
        marker.gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (!open || marker == null) return;
        GameManager gm = GameManager.Instance;
        bool show = gm == null || (gm.State == GameState.Playing && !gm.IsPaused);
        if (cam == null) cam = Camera.main;
        if (!show || cam == null) { group.alpha = 0f; hasShown = false; return; }

        float dt = Time.unscaledDeltaTime;
        fade = Mathf.Min(1f, fade + dt / Mathf.Max(0.01f, fadeSeconds));
        group.alpha = 1f - (1f - fade) * (1f - fade);

        Bounds b = plateCollider != null ? plateCollider.bounds : new Bounds(plate.transform.position, Vector3.zero);
        Vector3 target = new Vector3(b.center.x, b.max.y + heightAboveTop, b.center.z);
        Vector3 from = player != null ? player.position : cam.transform.position;
        int meters = Mathf.RoundToInt(Vector3.Distance(from, b.center));
        if (meters != shownMeters)
        {
            shownMeters = meters;
            distanceText.SetText("{0} m", meters); // dize ayırmaz
            chip.sizeDelta = new Vector2(Mathf.Max(72f, distanceText.preferredWidth + 32f), 34f);
        }

        Rect area = root.rect;
        Vector2 ac = area.center;
        Rect safe = new Rect(area.xMin + edgeInset, area.yMin + edgeInset, area.width - 2f * edgeInset, area.height - 2f * edgeInset);
        Vector2 safeC = safe.center - ac;
        Vector2 safeHalf = new Vector2(safe.width * 0.5f, safe.height * 0.5f);
        Vector3 sp = cam.WorldToScreenPoint(target);
        bool behind = sp.z < 0f;
        Vector2 local;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out local);
        local -= ac;

        // Ekranda: rozet tabağın üstünde; işaretçinin ucu hedef noktada.
        Vector2 badgePoint = local + new Vector2(0f, badgeSize * 0.5f + 17f);
        // Histerezis: ekrandayken güvenli alanın biraz dışına kadar ekranda kalır, kenardayken biraz içine girmeden dönmez.
        float band = hasShown && wasOnScreen ? modeHysteresis : -modeHysteresis;
        bool onScreen = !behind && Mathf.Abs(badgePoint.x - safeC.x) <= safeHalf.x + band && Mathf.Abs(badgePoint.y - safeC.y) <= safeHalf.y + band;
        bool modeChanged = hasShown && (onScreen != wasOnScreen || behind != wasBehind);
        if (!hasShown || onScreen != wasOnScreen) avoidOffset = Vector2.zero; // kaçış tarafı belleği her modda ayrı
        CollectObstacles();

        Vector2 anchor, desired, dir = Vector2.down;
        if (onScreen)
        {
            anchor = badgePoint;
            float lift = chip.sizeDelta.y * 0.5f + 3f;
            Vector2 half = new Vector2(Mathf.Max(badgeSize * 0.5f, chip.sizeDelta.x * 0.5f), badgeSize * 0.5f + chip.sizeDelta.y + 6f);
            desired = AvoidHud(anchor + new Vector2(0f, lift), half, Vector2.zero, safe, ac) - new Vector2(0f, lift);
        }
        else
        {
            // Ok yönü: ekran merkezinden hedefe. Kameranın arkasındaki hedef her zaman alt kenarda gösterilir
            // (ok aşağı: "arkanı dön"); sol/sağ tarafı korunur.
            dir = behind ? new Vector2(-local.x, -Mathf.Max(Mathf.Abs(local.y), Mathf.Abs(local.x) * 0.35f + 1f)) : local;
            if (dir.sqrMagnitude < 1f) dir = Vector2.down;
            dir.Normalize();
            // Kenar konumu: önde rozet noktasına giden ışın (ekran içi konumla sınırda birebir buluşur), arkada ok yönü.
            Vector2 ray = behind ? dir : badgePoint - safeC;
            if (ray.sqrMagnitude < 1f) ray = dir;
            ray.Normalize();
            float tx = Mathf.Abs(ray.x) > 1e-4f ? safeHalf.x / Mathf.Abs(ray.x) : float.MaxValue;
            float ty = Mathf.Abs(ray.y) > 1e-4f ? safeHalf.y / Mathf.Abs(ray.y) : float.MaxValue;
            anchor = safeC + ray * Mathf.Min(tx, ty);
            Vector2 slide = tx < ty ? Vector2.up : Vector2.right; // dikey kenarda yukarı/aşağı, yatay kenarda sağa/sola kayar.
            float box = badgeSize * 0.5f + 45f;
            desired = AvoidHud(anchor, new Vector2(box, box), slide, safe, ac);
        }

        // Yumuşatma (kare hızından bağımsız): hedef konum bu karede sürekli değiştiyse (kamera takibi, HUD kenarı boyunca
        // kayma) önceki konum aynı kadar taşınır, yani takip gecikmesizdir. Kesintili sıçramalar (HUD'dan kaçış tarafı
        // değişimi, mod geçişi, kameranın arkasına dönüş, beliren HUD öğesi) taşınmaz; konum hedefe üstel olarak yaklaşır.
        float k = 1f - Mathf.Exp(-Mathf.Max(0f, smoothing) * dt);
        if (!hasShown) shownPos = desired;
        else
        {
            Vector2 predicted = shownPos;
            Vector2 moved = desired - prevDesired, tracked = anchor - prevAnchor;
            bool follow = !modeChanged && (moved - tracked).magnitude <= tracked.magnitude + jumpTolerance;
            // Ekran kenarında, kamera konumunun ani değişiminden doğan çok hızlı kayma da sıçrama sayılır (ekrandayken
            // işaret tabağa bağlı kalır ve her zaman tam izler).
            if (follow && !onScreen && tracked.magnitude > Mathf.Max(jumpTolerance, edgeFollowSpeed * dt)) follow = false;
            if (follow) predicted += moved;
            shownPos = Vector2.Lerp(predicted, desired, k);
        }
        prevDesired = desired;
        float limX = safeHalf.x + modeHysteresis, limY = safeHalf.y + modeHysteresis;
        shownPos.x = Mathf.Clamp(shownPos.x, safeC.x - limX, safeC.x + limX);
        shownPos.y = Mathf.Clamp(shownPos.y, safeC.y - limY, safeC.y + limY);

        Place(shownPos, onScreen, dir, k, !hasShown || onScreen != wasOnScreen);
        prevAnchor = anchor;
        wasOnScreen = onScreen;
        wasBehind = behind;
        hasShown = true;
    }

    void Place(Vector2 badgePos, bool onScreen, Vector2 dir, float k, bool reset)
    {
        marker.anchoredPosition = badgePos;
        badge.anchoredPosition = Vector2.zero;
        pointer.gameObject.SetActive(onScreen);
        arrow.gameObject.SetActive(!onScreen);
        Vector2 chipTarget;
        if (onScreen)
        {
            pointer.anchoredPosition = new Vector2(0f, -badgeSize * 0.5f - 3f);
            chipTarget = new Vector2(0f, badgeSize * 0.5f + chip.sizeDelta.y * 0.5f + 6f);
        }
        else
        {
            // Ok hedefi her karede tam izler; yalnız tek karede büyük dönüşler (ör. kameranın arkasına geçiş) yumuşar.
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            if (reset) arrowOffset = 0f;
            else
            {
                float turn = Mathf.DeltaAngle(lastArrowAngle, angle);
                if (Mathf.Abs(turn) > arrowSnapDegrees) arrowOffset = Mathf.DeltaAngle(0f, arrowOffset - turn);
            }
            arrowOffset *= 1f - k;
            lastArrowAngle = angle;
            float shown = (angle + arrowOffset) * Mathf.Deg2Rad;
            Vector2 sdir = new Vector2(Mathf.Cos(shown), Mathf.Sin(shown));
            arrow.anchoredPosition = sdir * (badgeSize * 0.5f + 24f);
            arrow.localRotation = Quaternion.Euler(0f, 0f, shown * Mathf.Rad2Deg);
            // Çip okun karşı tarafında (ekranın içine doğru) durur.
            Vector2 inward = -sdir;
            float reach = Mathf.Abs(inward.x) * (chip.sizeDelta.x * 0.5f) + Mathf.Abs(inward.y) * (chip.sizeDelta.y * 0.5f);
            chipTarget = inward * (badgeSize * 0.5f + reach + 6f);
        }
        // Çip, ekran içi ↔ kenar geçişinde yeni yerine kayar.
        if (!hasShown) chipOffset = Vector2.zero;
        else if (reset) chipOffset += lastChipTarget - chipTarget;
        chipOffset *= 1f - k;
        lastChipTarget = chipTarget;
        chip.anchoredPosition = chipTarget + chipOffset;
    }

    /// <summary>
    /// İşaret kutusu (merkez, yarı boyut) HUD öğelerine değiyorsa en yakın boş yere taşınır: aday noktalar, her engelin
    /// (işaret boyu kadar büyütülmüş) kenarlarıdır; hiçbir engele değmeyen ve güvenli alanda kalan en yakın aday seçilir.
    /// slide sıfır değilse yalnız o eksen boyunca aranır (ekran kenarındaki ok kenarda kalır).
    /// Histerezis: önceki karede seçilen kaçış yönündeki adaylar sideHysteresis kadar daha yakın sayılır; böylece işaret bir
    /// engelin ortasından geçerken iki taraf arasında gidip gelmez.
    /// </summary>
    Vector2 AvoidHud(Vector2 center, Vector2 half, Vector2 slide, Rect safe, Vector2 areaCenter)
    {
        inflated.Clear();
        for (int i = 0; i < obstacles.Count; i++)
        {
            Rect o = obstacles[i];
            inflated.Add(new Rect(o.xMin - half.x - hudGap, o.yMin - half.y - hudGap, o.width + 2f * (half.x + hudGap), o.height + 2f * (half.y + hudGap)));
        }
        if (IsFree(center)) { avoidOffset = Vector2.zero; return center; }
        Rect bounds = new Rect(safe.x - areaCenter.x, safe.y - areaCenter.y, safe.width, safe.height);
        bool sticky = avoidOffset.sqrMagnitude > 0.01f;
        Vector2 best = center;
        float bestScore = float.MaxValue;
        for (int n = 0; n < inflated.Count; n++)
        {
            Rect r = inflated[n];
            for (int i = 0; i < 4; i++)
            {
                Vector2 c = center;
                if (i == 0) c.x = r.xMin - 0.5f; else if (i == 1) c.x = r.xMax + 0.5f;
                else if (i == 2) c.y = r.yMin - 0.5f; else c.y = r.yMax + 0.5f;
                if (slide == Vector2.up && i < 2) continue;    // dikey kenarda yalnız yukarı/aşağı
                if (slide == Vector2.right && i >= 2) continue; // yatay kenarda yalnız sağa/sola
                if (c.x < bounds.xMin - 0.5f || c.x > bounds.xMax + 0.5f || c.y < bounds.yMin - 0.5f || c.y > bounds.yMax + 0.5f) continue;
                if (!IsFree(c)) continue;
                Vector2 off = c - center;
                float score = off.magnitude;
                if (sticky && Vector2.Dot(off, avoidOffset) > 0f) score -= sideHysteresis; // aynı eksen ve aynı yön
                if (score < bestScore) { bestScore = score; best = c; }
            }
        }
        avoidOffset = best - center;
        return best;
    }

    bool IsFree(Vector2 p)
    {
        for (int i = 0; i < inflated.Count; i++) if (inflated[i].Contains(p)) return false;
        return true;
    }

    /// <summary>
    /// Görünen HUD öğelerinin dikdörtgenleri (ChallengeHUD kökünün yerel biriminde, merkez orijinli). Ekran kaplayan
    /// kökler ve görünmez (saydam ya da boş) öğeler atlanır; metinlerde yalnız yazının kendisi sayılır.
    /// </summary>
    void CollectObstacles()
    {
        obstacles.Clear();
        Vector2 c = root.rect.center;
        // Kök canvas listesi aralıkla yenilenir (sahne taraması ve dizi ayırımı her karede yapılmaz).
        float now = Time.unscaledTime;
        if (canvasRefreshAt < 0f || now >= canvasRefreshAt)
        {
            canvases.Clear();
            canvases.AddRange(FindObjectsOfType<Canvas>());
            canvasRefreshAt = now + Mathf.Max(0.1f, canvasRefreshSeconds);
        }
        for (int i = 0; i < canvases.Count; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace || !canvas.isActiveAndEnabled) continue;
            if (canvas.TryGetComponent(out SceneFader _)) continue;
            Transform ct = canvas.transform;
            for (int j = 0; j < ct.childCount; j++) AddObstacle(ct.GetChild(j), c);
        }
        for (int j = 0; j < root.childCount; j++)
        {
            Transform child = root.GetChild(j);
            if (child != marker) AddObstacle(child, c);
        }
    }

    void AddObstacle(Transform t, Vector2 c)
    {
        if (!t.gameObject.activeInHierarchy || t == root) return;
        var rt = t as RectTransform;
        if (rt == null) return;
        CanvasGroup g = t.GetComponentInParent<CanvasGroup>();
        if (g != null && g.alpha < 0.02f) return;
        Rect r;
        if (t.TryGetComponent(out TMP_Text text))
        {
            if (string.IsNullOrEmpty(text.text) || text.color.a < 0.02f) return;
            Bounds tb = text.textBounds;
            if (tb.size.x <= 0f) return;
            r = ToLocal(rt, new Vector3(tb.min.x, tb.min.y), new Vector3(tb.max.x, tb.max.y), c);
        }
        else
        {
            rt.GetWorldCorners(corners);
            r = ToLocal(null, corners[0], corners[2], c);
        }
        if (r.width <= 1f || r.height <= 1f) return;
        if (r.width * r.height > root.rect.width * root.rect.height * 0.5f) return; // ekranı kaplayan kökler (ör. ChallengeHUD)
        obstacles.Add(r);
    }

    Rect ToLocal(RectTransform space, Vector3 a, Vector3 b, Vector2 c)
    {
        if (space != null) { a = space.TransformPoint(a); b = space.TransformPoint(b); }
        Vector2 la = (Vector2)root.InverseTransformPoint(a) - c, lb = (Vector2)root.InverseTransformPoint(b) - c;
        return Rect.MinMaxRect(Mathf.Min(la.x, lb.x), Mathf.Min(la.y, lb.y), Mathf.Max(la.x, lb.x), Mathf.Max(la.y, lb.y));
    }
}
