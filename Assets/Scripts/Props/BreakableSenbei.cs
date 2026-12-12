using System;
using UnityEngine;

/// <summary>
/// Kırılan senbei (pirinç krakeri) köprü taşı.
/// - Top üstüne basınca çatlar: hafifçe sallanıp eğilir ve kırıntı döker (senbeiCrackTime).
/// - Sonra kırılır: collider ve görsel kapanır, önceden kurulmuş parçalar dağılarak düşer ve küçülüp kaybolur,
///   kırıntı patlaması çıkar. Top aşağıdaki güvenli bölgeye (engawa) düşer.
/// - senbeiRespawnTime sonra, üstünde/içinde top yoksa küçükten büyüyerek yeniden oluşur.
/// Kurulum: Temari > Kitchen > Build Level, GP_Senbei_XX_COL collider'larına ekler; parçalar SenbeiKit FBX'inden.
/// Ses ve efekt olayları dinler. Ayarlar PropSettings'te.
/// Aynı objede SenbeiMotion varsa senbei sağa sola kayar; görsel, parçalar ve kırıntılar kaymayı izler.
/// </summary>
[RequireComponent(typeof(Collider))]
public class BreakableSenbei : MonoBehaviour
{
    [SerializeField] PropSettings settings;
    [Tooltip("Sallanan ve kırılınca kapanan senbei görseli.")]
    [SerializeField] Transform visual;
    [Tooltip("Kırık parçalar (başta kapalı). Her birinde Rigidbody ve küçük bir collider bulunur.")]
    [SerializeField] Rigidbody[] pieces = new Rigidbody[0];
    [Tooltip("Kırıntılar (isteğe bağlı). Emisyonu kapalı; script Emit ile tetikler.")]
    [SerializeField] ParticleSystem crumbs;

    public event Action Cracked;
    public event Action Broken;
    public event Action Restored;

    enum State { Whole, Cracking, Broken, Growing }

    const float GrowTime = 0.25f;

    Collider col;
    SenbeiMotion motion;  // isteğe bağlı: senbei sağa sola kayar
    State state;
    float timer, crumbTimer;
    Vector3 visualPos, visualScale;
    Quaternion visualRot;
    Vector3[] piecePos, pieceScale;
    Quaternion[] pieceRot;
    Vector3 tilt;
    Collider temariCollider;
    Bounds home;          // collider kapalıyken bounds sıfır döner; yerleşim başta saklanır
    readonly Collider[] overlap = new Collider[8];
    Vector3 VisualHome;   // görselin dünya konumu (kayma yokken)

    /// <summary>Kayan senbei'nin merkezden şu anki kayması (hareketsizse sıfır).</summary>
    Vector3 Shift => motion != null ? motion.Offset : Vector3.zero;
    /// <summary>Senbei'nin şu anki yerleşimi (kaymayla birlikte).</summary>
    Bounds Home { get { Bounds b = home; b.center += Shift; return b; } }
    /// <summary>Çatlamadan kırılmaya süre: SenbeiMotion'da ayarlıysa o, değilse PropSettings.</summary>
    float CrackTime => motion != null && motion.crackTime > 0f ? motion.crackTime : settings.senbeiCrackTime;

    void Awake()
    {
        col = GetComponent<Collider>();
        motion = GetComponent<SenbeiMotion>();
        home = col.bounds;
        if (settings == null) Debug.LogError("BreakableSenbei: Settings alanı boş.", this);
        if (visual != null)
        {
            VisualHome = visual.position;
            visualPos = visual.localPosition;
            visualRot = visual.localRotation;
            visualScale = visual.localScale;
        }
        int n = pieces.Length;
        piecePos = new Vector3[n];
        pieceRot = new Quaternion[n];
        pieceScale = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            if (pieces[i] == null) continue;
            Transform t = pieces[i].transform;
            piecePos[i] = t.position;
            pieceRot[i] = t.rotation;
            pieceScale[i] = t.localScale;
            pieces[i].gameObject.SetActive(false);
        }
    }

    void OnCollisionStay(Collision c)
    {
        if (state != State.Whole || settings == null || c.rigidbody == null) return;
        if (c.rigidbody.GetComponent<TemariController>() == null) return;
        // Yalnızca üstten basınca (yandan sürtünmek kırmaz).
        bool top = false;
        for (int i = 0; i < c.contactCount; i++)
            if (Mathf.Abs(c.GetContact(i).normal.y) > 0.6f) { top = true; break; }
        if (!top) return;

        temariCollider = c.collider;
        state = State.Cracking;
        timer = 0f;
        tilt = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)).normalized;
        EmitCrumbs(4);
        Cracked?.Invoke();
    }

    void Update()
    {
        if (settings == null) return;
        float dt = Time.deltaTime;      // oyun duraklayınca durur
        timer += dt;
        switch (state)
        {
            case State.Cracking:
            {
                float k = Mathf.Clamp01(timer / CrackTime);
                if (visual != null)
                {
                    // Artan titreşim ve bir yana çökme.
                    float shake = settings.senbeiShake * k;
                    visual.localPosition = visualPos + new Vector3(
                        Mathf.Sin(timer * 61f) * shake, -k * k * settings.senbeiShake, Mathf.Cos(timer * 53f) * shake);
                    if (motion != null) visual.position += motion.Offset;
                    visual.localRotation = visualRot * Quaternion.AngleAxis(settings.senbeiTilt * k * k, Vector3.Cross(Vector3.up, tilt))
                                           * Quaternion.Euler(0f, Mathf.Sin(timer * 47f) * settings.senbeiTilt * 0.3f * k, 0f);
                }
                crumbTimer -= dt;
                if (crumbTimer <= 0f) { EmitCrumbs(2); crumbTimer = 0.12f; }
                if (timer >= CrackTime) Break();
                break;
            }
            case State.Whole:
                // Görsel, collider'la birlikte kayar (top taşınmadığı için fizik adımındaki kaymayla eşleşir).
                if (motion != null && visual != null) visual.position = VisualHome + motion.Offset;
                break;
            case State.Broken:
            {
                // Parçalar ömrünün son üçte birinde küçülüp kaybolur.
                float life = settings.senbeiPieceLifetime;
                float shrink = Mathf.Clamp01((timer - life * 0.66f) / (life * 0.34f));
                for (int i = 0; i < pieces.Length; i++)
                {
                    if (pieces[i] == null || !pieces[i].gameObject.activeSelf) continue;
                    if (shrink >= 1f) pieces[i].gameObject.SetActive(false);
                    else pieces[i].transform.localScale = pieceScale[i] * (1f - shrink);
                }
                if (timer >= settings.senbeiRespawnTime && !TemariInside()) BeginGrow();
                break;
            }
            case State.Growing:
            {
                float k = Mathf.Clamp01(timer / GrowTime);
                // Hafif taşarak yerine oturur (0.6 -> 1.05 -> 1).
                float s = k < 0.7f ? Mathf.Lerp(0.6f, 1.05f, k / 0.7f) : Mathf.Lerp(1.05f, 1f, (k - 0.7f) / 0.3f);
                if (visual != null) visual.localScale = visualScale * s;
                if (motion != null && visual != null) visual.position = VisualHome + motion.Offset;
                if (k >= 1f) { state = State.Whole; Restored?.Invoke(); }
                break;
            }
        }
    }

    void Break()
    {
        state = State.Broken;
        timer = 0f;
        col.enabled = false;
        if (visual != null)
        {
            visual.localPosition = visualPos;
            visual.localRotation = visualRot;
            visual.gameObject.SetActive(false);
        }
        Vector3 center = Home.center;
        for (int i = 0; i < pieces.Length; i++)
        {
            Rigidbody rb = pieces[i];
            if (rb == null) continue;
            Transform t = rb.transform;
            t.SetPositionAndRotation(piecePos[i] + Shift, pieceRot[i]);
            t.localScale = pieceScale[i];
            rb.gameObject.SetActive(true);
            rb.isKinematic = false;
            // Düşen parçalar topa çarpıp onu itmesin (IgnoreCollision obje kapanınca sıfırlanır; her kırılışta yeniden).
            if (temariCollider != null && rb.TryGetComponent(out Collider pc)) Physics.IgnoreCollision(pc, temariCollider);
            Vector3 outward = t.position - center;
            outward.y = 0f;
            Vector3 v = outward.normalized * settings.senbeiPieceSpeed + Vector3.down * settings.senbeiPieceSpeed * 0.3f;
            SetVelocity(rb, v);
            rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 6f;
        }
        EmitCrumbs(settings.senbeiCrumbCount);
        Broken?.Invoke();
    }

    void BeginGrow()
    {
        for (int i = 0; i < pieces.Length; i++)
            if (pieces[i] != null) pieces[i].gameObject.SetActive(false);
        state = State.Growing;
        timer = 0f;
        col.enabled = true;
        if (visual != null)
        {
            visual.localScale = visualScale * 0.6f;
            visual.gameObject.SetActive(true);
        }
    }

    /// <summary>Yeniden oluşacağı yerde top var mı (topun içinde belirmesin).</summary>
    bool TemariInside()
    {
        Bounds b = Home;
        int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * 0.1f, overlap, Quaternion.identity, ~0,
                                           QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
            if (overlap[i].attachedRigidbody != null && overlap[i].attachedRigidbody.GetComponent<TemariController>() != null)
                return true;
        return false;
    }

    void EmitCrumbs(int count)
    {
        if (crumbs == null || count <= 0) return;
        Bounds b = Home;
        crumbs.transform.position = new Vector3(b.center.x, b.min.y, b.center.z);
        crumbs.Emit(count);
    }

    static void SetVelocity(Rigidbody rb, Vector3 v)
    {
#if UNITY_6000_0_OR_NEWER
        rb.linearVelocity = v;
#else
        rb.velocity = v;
#endif
    }
}
