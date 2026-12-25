using UnityEngine;

/// <summary>
/// Menüdeki karides: imleç yaklaşınca oyundaki gibi zıplayarak kaçar; imleç uzaktayken küçük zıplamalarla gezinir.
/// Gövde her zaman gittiği yöne yumuşakça döner (tam 360°); kameraya dönmeye zorlanmaz.
/// Oyundaki PickupShrimp modelini ve ShrimpSettings'in poz açılarını kullanır; sipariş, bölge ya da Temari sistemi gerektirmez.
/// Kinematik Rigidbody ile hareket eder, yoluna çıkan Temari'leri hafifçe iter.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class MenuShrimp : MonoBehaviour
{
    [SerializeField] MenuPlayground playground;
    [SerializeField] ShrimpSettings pose;
    [Tooltip("PickupShrimp model kökü (Head, Seg_1.., Tail, Antenna_L/R).")]
    [SerializeField] Transform model;

    static readonly float[] Angles = { 0f, 30f, -30f, 60f, -60f, 95f, -95f, 135f, -135f, 180f };

    MenuPlaygroundSettings s;
    Rigidbody rb;
    Transform head, tail, antennaL, antennaR;
    readonly Transform[] segments = new Transform[5];
    readonly Quaternion[] segmentRest = new Quaternion[5];
    Quaternion headRest, tailRest, antennaLRest, antennaRRest;
    Vector3 modelRest;
    float joint, tailAngle, pitch, antenna;

    enum State { Idle, Curl, Air }
    State state;
    float time, idleTimer, hopScale = 1f;
    Vector3 from, to;
    Vector2 lastPointer;
    bool pointerSeen, fleeing;
    Vector3 heading;              // hedef yön: hareketin yönü
    float yaw, turnVelocity;

    /// <summary>Kaçış sayacı (yalnız test ve ayar için).</summary>
    public int FleeHops { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (playground == null || pose == null || model == null)
        {
            Debug.LogError("MenuShrimp: Playground, Pose ya da Model alanı boş.", this);
            enabled = false;
            return;
        }
        s = playground.Settings;
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Head") head = t;
            else if (t.name == "Tail") tail = t;
            else if (t.name == "Antenna_L") antennaL = t;
            else if (t.name == "Antenna_R") antennaR = t;
            else for (int i = 0; i < 5; i++) if (t.name == "Seg_" + (i + 1)) segments[i] = t;
        }
        headRest = head.localRotation; tailRest = tail.localRotation;
        antennaLRest = antennaL.localRotation; antennaRRest = antennaR.localRotation;
        for (int i = 0; i < 5; i++) segmentRest[i] = segments[i].localRotation;
        modelRest = model.localPosition;
        heading = Flat(transform.forward).normalized;
        yaw = transform.eulerAngles.y;
        pitch = pose.idlePitchDegrees;
        idleTimer = Random.Range(s.shrimpIdleHop.x, s.shrimpIdleHop.y);
    }

    void Update()
    {
        time += Time.deltaTime;
        bool threat = PointerThreat(out Vector3 away);
        // Yön hareketten gelir: kaçarken imlecin tersi, sonra gerçek zıplama yönü. İndikten sonra o yönde kalır.
        if (threat && state != State.Air) heading = away;
        Turn();

        if (state == State.Idle)
        {
            idleTimer -= Time.deltaTime;
            if (threat) Begin(true);
            else if (idleTimer <= 0f)
            {
                heading = Landing(Quaternion.Euler(0f, Random.Range(-s.shrimpWanderDegrees, s.shrimpWanderDegrees), 0f) * heading, s.shrimpWanderDistance) - transform.position;
                if (Flat(heading).sqrMagnitude < 1e-4f) heading = transform.forward;
                heading = Flat(heading).normalized;
                Begin(false);
            }
        }
        else if (state == State.Curl)
        {
            if (time >= (fleeing ? 0.07f : 0.3f)) Jump(heading);
        }
        else
        {
            float p = Mathf.Clamp01(time / (s.shrimpHopSeconds * Mathf.Lerp(0.8f, 1f, hopScale)));
            rb.MovePosition(Vector3.Lerp(from, to, p));
            if (p >= 1f)
            {
                state = State.Idle; time = 0f;
                idleTimer = Random.Range(s.shrimpIdleHop.x, s.shrimpIdleHop.y);
            }
        }
        Animate();
    }

    /// <summary>İmleç ışını yakından geçiyor mu? away = kaçış yönü.</summary>
    bool PointerThreat(out Vector3 away)
    {
        Vector3 me = transform.position + Vector3.up * 0.4f;
        away = heading;
        if (!MenuPlayground.TryGetPointer(out Vector2 screen)) return false;
        // Menü açılırken duran imleç karidesi kaçırmaz; ilk harekete kadar beklenir.
        if (!pointerSeen) { if (lastPointer == default) lastPointer = screen; pointerSeen = (screen - lastPointer).sqrMagnitude > 9f; }
        if (!pointerSeen) return false;

        Ray ray = playground.View.ScreenPointToRay(screen);
        Vector3 near = ray.GetPoint(Mathf.Max(0f, Vector3.Dot(me - ray.origin, ray.direction)));
        Vector3 offset = me - near;
        Vector3 flat = Flat(offset);
        if (flat.sqrMagnitude < 0.02f) flat = playground.View.transform.right * (Random.value < 0.5f ? -1f : 1f);
        flat += Vector3.forward * (offset.y * 0.8f);
        if (offset.magnitude < s.shrimpFleeRadius) { away = Flat(flat).normalized; return true; }
        return false;
    }

    void Begin(bool flee) { state = State.Curl; time = 0f; fleeing = flee; }

    void Jump(Vector3 dir)
    {
        state = State.Air; time = 0f;
        from = transform.position;
        hopScale = fleeing ? 1f : 0.45f;
        to = Landing(dir, fleeing ? s.shrimpHopDistance : s.shrimpWanderDistance);
        Vector3 travel = Flat(to - from);
        if (travel.sqrMagnitude > 1e-4f) heading = travel.normalized;
        if (fleeing) FleeHops++;
    }

    /// <summary>İstenen yöne en yakın, alanın içinde kalan iniş noktası.</summary>
    Vector3 Landing(Vector3 dir, float distance)
    {
        dir = Flat(dir).normalized;
        foreach (float a in Angles)
        {
            Vector3 p = transform.position + Quaternion.Euler(0f, a, 0f) * dir * distance;
            if (Inside(p)) return p;
        }
        return transform.position;
    }

    bool Inside(Vector3 world)
    {
        Vector3 p = playground.transform.InverseTransformPoint(world);
        Vector4 a = s.shrimpArea;
        return Mathf.Abs(p.x - a.x) <= a.z && Mathf.Abs(p.z - a.y) <= a.w;
    }

    void Turn()
    {
        if (Time.deltaTime <= 0f) return;
        float goal = Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg;
        float smooth = fleeing && state != State.Idle ? s.shrimpFleeTurnSeconds : s.shrimpIdleTurnSeconds;
        yaw = Mathf.SmoothDampAngle(yaw, goal, ref turnVelocity, smooth);
        // Rigidbody üzerinden: transform'a yazmak aynı adımdaki MovePosition'ı iptal eder.
        rb.MoveRotation(Quaternion.Euler(0f, yaw, 0f));
    }

    // Pozlar oyundaki ShrimpHopAnimator ile aynı açıları kullanır.
    void Animate()
    {
        float j = 0f, t = 0f, h = 0f, a = 0f, pi = pose.idlePitchDegrees;
        if (state == State.Curl)
        {
            j = pose.curlJointDegrees; t = pose.curlTailDegrees; pi = pose.curlPitchDegrees; h = -pose.curlSink;
        }
        else if (state == State.Air)
        {
            float p = Mathf.Clamp01(time / s.shrimpHopSeconds);
            float open = Mathf.Sin(p * Mathf.PI);
            j = pose.stretchJointDegrees * open; t = pose.stretchTailDegrees * open;
            pi = Mathf.Lerp(pose.curlPitchDegrees, pose.stretchPitchDegrees, open);
            h = s.shrimpHopHeight * hopScale * 4f * p * (1f - p);
            a = pose.antennaSwingDegrees * open;
        }
        float k = 1f - Mathf.Exp(-24f * Time.deltaTime);
        joint = Mathf.Lerp(joint, j, k); tailAngle = Mathf.Lerp(tailAngle, t, k);
        pitch = Mathf.Lerp(pitch, pi, k); antenna = Mathf.Lerp(antenna, a, k);

        float wag = state == State.Idle ? Mathf.Sin(Time.time * 5f) * 5f : 0f;
        for (int i = 0; i < 5; i++) segments[i].localRotation = segmentRest[i] * Quaternion.Euler(joint, 0f, 0f);
        tail.localRotation = tailRest * Quaternion.Euler(tailAngle + wag, 0f, 0f);
        head.localRotation = headRest * Quaternion.Euler(pitch, 0f, 0f);
        float sway = Mathf.Sin(Time.time * 3f) * 5f;
        antennaL.localRotation = antennaLRest * Quaternion.Euler(antenna + sway, 0f, 0f);
        antennaR.localRotation = antennaRRest * Quaternion.Euler(antenna - sway, 0f, 0f);
        model.localPosition = modelRest + Vector3.up * (h / Mathf.Max(0.01f, transform.lossyScale.y));
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
