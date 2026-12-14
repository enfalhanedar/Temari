using UnityEngine;

/// <summary>
/// SE417 arenasının oturum kurulumu (yalnız SE417_OpenArena sahnesinde). Ayarlar ArenaSessionSettings'tedir.
/// - Düşme yüksekliğini arenaya göre ayarlar (sahne Level01'den kopyalandığı için TemariHealth'te mutfağın 5 m değeri
///   kalmıştı; arena zemini 0 m olduğundan top her karede düşmüş sayılıp kalpleri kaybediyordu).
/// - Free-roam test modu: hasar yok, süre akmaz, tarif gerekmez (isteğe bağlı olarak tabak baştan aktif).
///   GEÇİCİ test aracı: zorluk menüsü ve teslim yapısı kurulunca yeniden değerlendirilir.
/// </summary>
[DefaultExecutionOrder(-50)]
public class ArenaSession : MonoBehaviour
{
    [SerializeField] ArenaSessionSettings settings;
    [SerializeField] TemariHealth temariHealth;

    GUIStyle labelStyle;

    public bool FreeRoam => settings != null && settings.freeRoam;

    void Awake()
    {
        if (settings == null) { Debug.LogError("ArenaSession: Settings alanı boş.", this); return; }
        if (temariHealth == null) temariHealth = FindObjectOfType<TemariHealth>();
        if (temariHealth != null)
        {
            temariHealth.FallY = settings.fallY;
            temariHealth.DamageDisabled = settings.freeRoam;
        }
    }

    void Start()
    {
        if (!FreeRoam) return;
        if (GameManager.Instance != null) GameManager.Instance.TimerPaused = true;
        if (settings.freeRoamOpenPlate && OrderManager.Instance != null) OrderManager.Instance.CompleteForTesting();
        Debug.Log("ArenaSession: FREE ROAM açık (hasar yok, süre durdu, tarif gerekmiyor).");
    }

    void OnGUI()
    {
        if (!FreeRoam || !settings.showFreeRoamLabel) return;
        if (labelStyle == null)
            labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, normal = { textColor = new Color(1f, 0.95f, 0.85f) } };
        GUI.Label(new Rect(12f, Screen.height - 34f, 600f, 28f), "FREE ROAM — no damage, no timer, no recipe", labelStyle);
    }
}
