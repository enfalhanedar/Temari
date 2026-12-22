using System;
using UnityEngine;

/// <summary>
/// Kalpler, hasar, düşme ve respawn (GDD slayt 8).
/// - 5 kalp. Düşmek: -1 kalp ve son checkpoint'e (yoksa level başına) dönüş. Süre akmaya devam eder.
/// - Hasar aldıktan sonra kısa süre hasar almaz (Wasabi için, hafta 5'te kullanılacak).
/// Temari objesine eklenir.
/// </summary>
[RequireComponent(typeof(TemariController))]
public class TemariHealth : MonoBehaviour
{
    [Tooltip("GDD: 5")]
    [SerializeField] int maxHearts = 5;
    [Tooltip("Hasardan sonra hasar almama süresi (s). GDD 'brief' diyor, 1 s varsayım.")]
    [SerializeField] float invulnerableSeconds = 1f;
    [Tooltip("Top bu yüksekliğin altına inerse düşmüş sayılır.")]
    [SerializeField] float fallY = -10f;
    [Tooltip("Level başı. Boş bırakılırsa topun sahnedeki başlangıç konumu kullanılır. Checkpoint'ler oyun sırasında değiştirir.")]
    [SerializeField] Transform spawnPoint;
    [Tooltip("GEÇİCİ: oyun durumu yöneticisi gelene kadar, kalp bitince kalpleri doldurup başa döndürür.")]
    [SerializeField] bool temporaryReviveOnDeath = true;

    public int Hearts { get; private set; }
    public int MaxHearts => maxHearts;
    public bool IsInvulnerable => invulnerableTimer > 0f;
    public bool IsDead { get; private set; }
    /// <summary>
    /// Açıkken hasar ve düşme kalp götürmez (düşen top yine respawn olur). Varsayılan kapalı; yalnız test modları açar
    /// (ör. SE417 arenasının free-roam modu).
    /// </summary>
    public bool DamageDisabled { get; set; }
    /// <summary>Düşme yüksekliği. Varsayılan Inspector değeridir; sahneye özel kurulumlar (ör. ArenaSession) değiştirir.</summary>
    public float FallY { get => fallY; set => fallY = value; }

    /// <summary>
    /// Kalp sayısını değiştirir ve kalpleri doldurur (Challenge Mode zorluk preset'leri). HUD'un Start'ından önce,
    /// bir Awake içinde çağrılmalıdır. Çağrılmazsa Inspector değeri kullanılır.
    /// </summary>
    public void ConfigureMaxHearts(int hearts)
    {
        maxHearts = Mathf.Max(1, hearts);
        Hearts = maxHearts;
        HeartsChanged?.Invoke(Hearts);
    }

    /// <summary>Hasar sonrası koruma süresini değiştirir (Challenge Mode zorluk preset'leri). Negatif değer = Inspector değeri korunur.</summary>
    public void ConfigureInvulnerability(float seconds)
    {
        if (seconds >= 0f) invulnerableSeconds = seconds;
    }

    /// <summary>Hasar sonrası koruma süresi (s).</summary>
    public float InvulnerableSeconds => invulnerableSeconds;

    /// <summary>Kalan kalp sayısı ile çağrılır (HUD için).</summary>
    public event Action<int> HeartsChanged;
    /// <summary>Düşüp başa dönünce çağrılır.</summary>
    public event Action Respawned;
    /// <summary>Kalpler 0 olunca çağrılır (kaybetme koşulu).</summary>
    public event Action Died;

    TemariController controller;
    Vector3 startPosition;
    float invulnerableTimer;

    void Awake()
    {
        controller = GetComponent<TemariController>();
        startPosition = transform.position;
        Hearts = maxHearts;
    }

    void Update()
    {
        if (invulnerableTimer > 0f) invulnerableTimer -= Time.deltaTime;
        if (!IsDead && transform.position.y < fallY) FallOut();
    }

    /// <summary>
    /// Düşman ve tehlikeler bunu çağırır. Hasar verildiyse true döner;
    /// hasar almama süresindeyse hiçbir şey olmaz ve false döner.
    /// </summary>
    public bool TakeDamage(int amount = 1)
    {
        if (IsDead || IsInvulnerable || DamageDisabled) return false;
        LoseHearts(amount);
        if (!IsDead) invulnerableTimer = invulnerableSeconds;
        return true;
    }

    /// <summary>Düşüşte dönülecek nokta (son checkpoint ya da level başı; boşsa başlangıç konumu).</summary>
    public Transform RespawnPoint => spawnPoint;

    /// <summary>Checkpoint'ler çağırır: sonraki düşüşte bu noktaya dönülür.</summary>
    public void SetRespawnPoint(Transform point)
    {
        if (point != null) spawnPoint = point;
    }

    /// <summary>Topu son checkpoint'e (yoksa level başına) taşır. Toplanan malzemelere dokunmaz.</summary>
    public void Respawn()
    {
        controller.Teleport(spawnPoint != null ? spawnPoint.position : startPosition);
        Respawned?.Invoke();
    }

    void FallOut()
    {
        // Düşmek, hasar almama süresinde olsa bile kalp götürür.
        if (DamageDisabled) { Respawn(); return; }
        LoseHearts(1);
        if (!IsDead) Respawn();
    }

    void LoseHearts(int amount)
    {
        Hearts = Mathf.Max(0, Hearts - amount);
        HeartsChanged?.Invoke(Hearts);
        if (Hearts > 0) return;

        IsDead = true;
        Died?.Invoke();

        if (temporaryReviveOnDeath)
        {
            Debug.Log("Kalpler bitti: KAYBETTIN. (Gecici: kalpler dolduruldu, basa donuldu.)");
            IsDead = false;
            Hearts = maxHearts;
            HeartsChanged?.Invoke(Hearts);
            Respawn();
        }
    }
}
