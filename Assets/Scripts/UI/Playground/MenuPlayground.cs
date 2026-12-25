using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Ana menülerin etkileşimli oyun alanı (MenuEnvironment prefab'ı): Temari havuzunu döndürür. Ara sıra yukarıdan Temari düşürür,
/// duranları hafifçe yuvarlar, kadrajın iyice dışına çıkanları görünmeden geri dönüştürür. Ekran kenarında duvar yoktur.
/// İmleç konumu EventSystem'in girdi modülünden okunur; tutma EventSystem ve kameradaki PhysicsRaycaster ile çalışır,
/// bu yüzden menü butonlarının üstündeki tıklamalar Temari'ye geçmez.
/// </summary>
public class MenuPlayground : MonoBehaviour
{
    [SerializeField] MenuPlaygroundSettings settings;
    [SerializeField] Camera view;
    [Tooltip("Sahnedeki Temari'ler. Kapalı olanlar ilk düşüşler için beklemededir.")]
    [SerializeField] MenuTemari[] temari = new MenuTemari[0];

    [Tooltip("Zeminin collider'ı (üst yüzü bu objenin yüksekliğindedir).")]
    [SerializeField] Collider deck;

    readonly Queue<MenuTemari> waiting = new Queue<MenuTemari>();
    readonly List<MenuTemari> active = new List<MenuTemari>();   // en eski başta
    float dropTimer, nudgeTimer;
    GameObject menuSelection;     // menüde en son seçili öğe

    public MenuPlaygroundSettings Settings => settings;
    public Camera View => view;
    public int ActiveCount => active.Count;

    /// <summary>Merkez zeminin üstünde mi (kenardan düşenler ve altındakiler hariç)?</summary>
    public bool OverDeck(Vector3 p)
    {
        if (deck == null || p.y < transform.position.y) return false;
        Bounds b = deck.bounds;
        return p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z;
    }

    /// <summary>İmlecin ekran konumu; EventSystem yoksa false.</summary>
    public static bool TryGetPointer(out Vector2 screen)
    {
        screen = default;
        EventSystem es = EventSystem.current;
        BaseInputModule module = es != null ? es.currentInputModule : null;
        if (module == null || module.input == null) return false;
        screen = module.input.mousePosition;
        return screen.x >= 0f && screen.y >= 0f && screen.x <= Screen.width && screen.y <= Screen.height;
    }

    void Awake()
    {
        if (settings == null || view == null)
        {
            Debug.LogError("MenuPlayground: Settings ya da View alanı boş.", this);
            enabled = false;
            return;
        }
        foreach (MenuTemari t in temari)
        {
            if (t == null) continue;
            t.Setup(this);
            if (t.gameObject.activeSelf) active.Add(t); else waiting.Enqueue(t);
        }
        dropTimer = settings.firstDropDelay;
        nudgeTimer = Pick(settings.nudgeInterval);
    }

    /// <summary>
    /// Temari'ye tıklamak EventSystem seçimini boşaltır; menü klavyeyle kullanılmaya devam etsin diye son seçim geri verilir.
    /// </summary>
    public void RestoreMenuSelection()
    {
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject == null && menuSelection != null && menuSelection.activeInHierarchy)
            es.SetSelectedGameObject(menuSelection);
    }

    void LateUpdate()
    {
        EventSystem es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null) menuSelection = es.currentSelectedGameObject;
    }

    void Update()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            MenuTemari t = active[i];
            if (t.Grabbed || !IsGone(t.transform.position)) continue;
            t.gameObject.SetActive(false);
            active.RemoveAt(i);
            waiting.Enqueue(t);
        }

        dropTimer -= Time.deltaTime;
        if (dropTimer <= 0f)
        {
            dropTimer = Pick(settings.dropInterval) * (active.Count < settings.minActive ? 0.35f : 1f);
            if (waiting.Count > 0) Drop(waiting.Dequeue());
            else SendOldestAway();
        }

        nudgeTimer -= Time.deltaTime;
        if (nudgeTimer <= 0f)
        {
            nudgeTimer = Pick(settings.nudgeInterval);
            if (active.Count > 0)
            {
                MenuTemari t = active[Random.Range(0, active.Count)];
                // Kadrajın ortasındaki rastgele bir noktaya doğru: Temari'ler zamanla kameranın önüne yığılmaz.
                Vector3 dir = transform.TransformPoint(new Vector3(Pick(settings.dropX), 0f, Pick(settings.dropZ))) - t.transform.position;
                dir.y = 0f;
                if (t.IsIdle && dir.sqrMagnitude > 0.5f) t.Push(dir.normalized * Pick(settings.nudgeSpeed));
            }
        }
    }

    bool IsGone(Vector3 p)
    {
        if (p.y < transform.position.y + settings.recycleBelow) return true;
        Vector3 v = view.WorldToViewportPoint(p);
        float m = settings.recycleViewportMargin;
        return v.z < 0f || v.x < -m || v.x > 1f + m || v.y < -m;
    }

    void Drop(MenuTemari t)
    {
        Vector3 p = new Vector3(Pick(settings.dropX), settings.dropHeight, Pick(settings.dropZ));
        t.transform.SetPositionAndRotation(transform.TransformPoint(p), Random.rotation);
        t.gameObject.SetActive(true);
        t.Launch(new Vector3(Random.Range(-0.8f, 0.8f), 0f, Random.Range(-0.3f, 0.3f)), Random.insideUnitSphere * 3f);
        active.Add(t);
    }

    void SendOldestAway()
    {
        foreach (MenuTemari t in active)
        {
            if (!t.IsIdle) continue;
            float side = view.WorldToViewportPoint(t.transform.position).x < 0.5f ? -1f : 1f;
            t.Push(view.transform.right * side * settings.leaveSpeed);
            active.Remove(t);
            active.Add(t);
            return;
        }
    }

    static float Pick(Vector2 range) => Random.Range(range.x, range.y);
}
