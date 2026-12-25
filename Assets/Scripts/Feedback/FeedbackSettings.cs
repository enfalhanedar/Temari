using System;
using UnityEngine;

/// <summary>Tek seferlik bir geri bildirim: ses (birkaç klipten rastgele) ve/veya parçacık efekti.</summary>
[Serializable]
public class FeedbackCue
{
    [Tooltip("Her çalışta biri rastgele seçilir. Boşsa ses çalınmaz.")]
    public AudioClip[] clips;
    [Range(0f, 1f)] public float volume = 0.8f;
    [Tooltip("Perde aralığı (en az, en çok). Aynı ses tekrar ederken bıktırmasın diye her çalışta değişir.")]
    public Vector2 pitch = new Vector2(0.95f, 1.05f);
    [Tooltip("Açık: ses geldiği yerden duyulur (3D). Kapalı: her yerden aynı (arayüz sesleri).")]
    public bool spatial = true;
    [Tooltip("İki çalış arasındaki en kısa süre (s). Üst üste binen tekrarları önler.")]
    [Min(0f)] public float minInterval = 0.05f;
    [Tooltip("Bu ses çalarken öteki seslerin ne kadar kısılacağı (0: kısılmaz, 1: tamamen susar). Önemli sesler bastırılmasın diye.")]
    [Range(0f, 1f)] public float duck = 0f;
    [Tooltip("Çalınacak parçacık efekti (Temari > Setup Feedback üretir). Boşsa efekt yok.")]
    public GameObject effect;
    [Tooltip("Efekt bu süre sonra silinir (s).")]
    [Min(0.1f)] public float effectLifetime = 3f;
}

/// <summary>Hıza göre sesi ve perdesi değişen sürekli ses (ör. yuvarlanma).</summary>
[Serializable]
public class LoopCue
{
    public AudioClip clip;
    [Tooltip("Ses düzeyi: durgunken ve en yüksek hızda.")]
    public Vector2 volume = new Vector2(0f, 0.6f);
    [Tooltip("Perde: durgunken ve en yüksek hızda.")]
    public Vector2 pitch = new Vector2(0.8f, 1.3f);
    [Tooltip("Ses düzeyi ve perdenin en yüksek değere ulaştığı hız (m/s).")]
    [Min(0.1f)] public float fullSpeed = 8f;
}

/// <summary>
/// Ses ve efekt ayarları: hangi olayda hangi ses ve efektin çalınacağı.
/// Klip ya da efekt boş bırakılan olaylar sessizce atlanır; oyun kodu bunları bilmez.
/// Oluşturmak için: Temari > Setup Feedback (ya da Create > Temari > Feedback Settings).
/// </summary>
[CreateAssetMenu(fileName = "FeedbackSettings", menuName = "Temari/Feedback Settings")]
public class FeedbackSettings : ScriptableObject
{
    [Header("Genel")]
    [Tooltip("Bütün efekt seslerinin ana düzeyi (ileride ayarlar menüsü bağlanır).")]
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Tooltip("Müzik düzeyi (müzik sistemi eklenince kullanılır).")]
    [Range(0f, 1f)] public float musicVolume = 0.7f;
    [Tooltip("Aynı anda çalabilecek en fazla ses.")]
    [Range(4, 32)] public int voices = 16;
    [Tooltip("3D seslerin tam duyulduğu ve artık duyulmadığı mesafeler (m).")]
    public Vector2 spatialDistance = new Vector2(3f, 35f);
    [Tooltip("Kısma (cue.duck) bu süre tam uygulanır, sonra ikinci süre içinde geri açılır (s).")]
    public Vector2 duckTiming = new Vector2(0.35f, 0.5f);

    [Header("Temari")]
    public FeedbackCue jump = new FeedbackCue();
    public FeedbackCue dash = new FeedbackCue();
    public FeedbackCue boost = new FeedbackCue();
    public FeedbackCue land = new FeedbackCue();
    [Tooltip("Bu hızdan (m/s) yavaş inişler ses ve efekt çıkarmaz.")]
    [Min(0f)] public float landMinSpeed = 3.5f;
    [Tooltip("İnişin en güçlü duyulduğu düşüş hızı (m/s).")]
    [Min(0.1f)] public float landFullSpeed = 10f;
    public FeedbackCue riceThrow = new FeedbackCue();
    public FeedbackCue riceHit = new FeedbackCue();
    public FeedbackCue damage = new FeedbackCue { spatial = false };
    public FeedbackCue respawn = new FeedbackCue { spatial = false };
    public LoopCue roll = new LoopCue();

    [Header("Engeller ve düşmanlar")]
    [Tooltip("Chopstick savurması. Şiddet, eklenen hıza göre ses düzeyini ölçekler.")]
    public FeedbackCue chopstickHit = new FeedbackCue();
    public FeedbackCue wasabiNotice = new FeedbackCue();
    public FeedbackCue wasabiChase = new FeedbackCue();
    public FeedbackCue wasabiHit = new FeedbackCue();
    public FeedbackCue shrimpHop = new FeedbackCue { volume = 0.4f };
    public FeedbackCue shrimpLand = new FeedbackCue { volume = 0.4f };

    [Header("Sipariş ve oyun akışı")]
    public FeedbackCue ingredientCollected = new FeedbackCue();
    public FeedbackCue orderCompleted = new FeedbackCue { spatial = false };
    public FeedbackCue delivered = new FeedbackCue();
    public FeedbackCue won = new FeedbackCue { spatial = false };
    public FeedbackCue lost = new FeedbackCue { spatial = false };
    [Tooltip("Sürenin son saniyelerinde her saniye çalar.")]
    public FeedbackCue timerTick = new FeedbackCue { spatial = false, minInterval = 0.5f };
    [Tooltip("Tik sesinin başladığı kalan süre (s).")]
    [Min(0f)] public float timerWarningSeconds = 10f;
}
