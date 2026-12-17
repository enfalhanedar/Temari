using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Bir ipucunun ne zaman aday olduğu.</summary>
public enum TutorialTrigger
{
    /// <summary>Ön koşulları tamamlanınca.</summary>
    Start,
    /// <summary>triggerKey olaylarından biri gelince (ör. "jump", "goalsMet"; "a|b" ile birden fazla).</summary>
    Event,
    /// <summary>Oyuncu triggerKey hedeflerinden birine radius kadar yaklaşınca (ör. "mochi", "wasabi").</summary>
    Proximity,
}

/// <summary>
/// Tek bir öğretici ipucu. Metinde [Tuş] yazımı tuş kapağı olarak çizilir; "\n" yeni satırdır.
/// Tamamlanma: completeOn anahtarlarının hepsi oturumda gerçekleşince (önceden yapılmışsa ipucu hiç gösterilmez).
/// </summary>
[Serializable]
public class TutorialHint
{
    [Tooltip("Kalıcı kayıt ve 'requires' için benzersiz ad.")]
    public string id = "hint";
    [Tooltip("Kartın küçük başlığı (boş olabilir).")]
    public string title = "";
    [TextArea(2, 4)] public string text = "[Space]  Jump";

    public TutorialTrigger trigger = TutorialTrigger.Start;
    [Tooltip("Event: olay anahtarları, Proximity: hedef anahtarı. '|' ile ayrılır.")]
    public string triggerKey = "";
    [Tooltip("Proximity için yaklaşma mesafesi (m).")]
    [Min(0f)] public float radius = 8f;

    [Tooltip("Önce tamamlanması gereken ipucu id'leri.")]
    public string[] requires = new string[0];
    [Tooltip("Hepsi gerçekleşince ipucu kapanır (ör. move, look, jump, boost, airJump, airDash, collect, delivered).")]
    public string[] completeOn = new string[0];
    [Tooltip("Ekranda kalma süresi (s, oyun zamanı). 0 = tamamlanana kadar.")]
    [Min(0f)] public float duration = 0f;
    [Tooltip("Yüksek öncelik önce gösterilir ve süresiz bir ipucunu geçici olarak böler.")]
    public int priority = 50;
    [Tooltip("Açıksa bir kez tamamlanınca/gösterilince kaydedilir ve sonraki oyunlarda çıkmaz. Kapalıysa her oturumda bir kez.")]
    public bool persistent = true;
}

/// <summary>Kontroller listesindeki bir satır (pause › Controls).</summary>
[Serializable]
public class TutorialControl
{
    [Tooltip("Tuş kapakları, ör. \"[W][A][S][D]\" ya da \"[Ctrl] / [RMB]\".")]
    public string keys = "[Space]";
    public string action = "Jump";
}

/// <summary>Hedef kartının bir aşaması. Metindeki {anahtar} değerleri level köprüsü tarafından doldurulur.</summary>
[Serializable]
public class TutorialObjective
{
    public string key = "gather";
    [TextArea(1, 3)] public string text = "Collect treasures: {score} / {target} points";
}

/// <summary>
/// Level başına öğretici içeriği ve ayarları (Challenge ve Adventure için ortak veri modeli).
/// Bir level köprüsü (ör. ChallengeTutorial) olayları TutorialDirector.Notify ile bildirir; içerik buradan okunur.
/// </summary>
[CreateAssetMenu(menuName = "Temari/Tutorial/Tutorial Content", fileName = "Tutorial")]
public class TutorialContent : ScriptableObject
{
    [Tooltip("Kalıcı ilerleme anahtarı (her level/mod için farklı).")]
    public string profileId = "level";

    [Header("Giriş kartı (ilk girişte; açıkken oyun ve süre durur)")]
    public bool showIntro = true;
    public string introTitle = "Welcome";
    [TextArea(2, 6)] public string introBody = "";
    public string introPrompt = "[Enter]  Begin";

    [Header("Hedef kartı (her zaman; öğretici kapalıyken de)")]
    public bool showObjective = true;
    public string objectiveHeader = "Objective";
    public List<TutorialObjective> objectives = new List<TutorialObjective>();

    [Header("İpuçları")]
    public List<TutorialHint> hints = new List<TutorialHint>();

    [Header("Kontroller (pause › Controls)")]
    public string controlsTitle = "Controls";
    public List<TutorialControl> controls = new List<TutorialControl>();

    [Header("Eylem eşikleri")]
    [Tooltip("\"move\" için yatayda gidilecek mesafe (m).")]
    [Min(0f)] public float moveDistance = 4f;
    [Tooltip("\"look\" için toplam fare hareketi (eksen birimi).")]
    [Min(0f)] public float lookAmount = 20f;

    [Header("Zamanlama (s)")]
    [Tooltip("Sahne açıldıktan sonra ilk ipucuna kadar.")]
    [Min(0f)] public float startDelay = 1f;
    [Tooltip("İki ipucu arasındaki boşluk.")]
    [Min(0f)] public float hintGap = 1.2f;
    [Tooltip("Tamamlanınca onay işaretiyle bekleme.")]
    [Min(0f)] public float completeHold = 0.7f;
    [Tooltip("Event tetikleyicisinin aday kalma süresi.")]
    [Min(0f)] public float eventWindow = 4f;
    [Min(0.05f)] public float proximityInterval = 0.25f;
    [Tooltip("Yakınlık hedeflerinin yeniden taranma aralığı (sonradan doğan düşmanlar için).")]
    [Min(0.1f)] public float targetRefresh = 2f;
    [Min(0.01f)] public float fadeSeconds = 0.25f;

    [Header("Yerleşim (1920×1080 referans)")]
    [Tooltip("İpucu kartının sol alt köşesi (ekranın sol altından).")]
    public Vector2 hintPosition = new Vector2(36f, 72f);
    [Tooltip("Hedef kartının genişliği; sipariş fişi varsa onun altına hizalanır.")]
    [Min(100f)] public float objectiveWidth = 380f;
    [Min(200f)] public float introWidth = 680f;

    public TutorialHint Find(string id)
    {
        foreach (TutorialHint h in hints) if (h != null && h.id == id) return h;
        return null;
    }

    public string Objective(string key)
    {
        foreach (TutorialObjective o in objectives) if (o != null && o.key == key) return o.text;
        return null;
    }
}
