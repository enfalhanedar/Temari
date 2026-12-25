using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Menü oyun alanındaki Temari: sade Rigidbody, fareyle tutma/kaldırma/fırlatma ve ucuz yumuşak görünüm.
/// Ezilme köşe deformasyonu değildir: "Squash" pivotu dünya ekseninde ölçeklenir, "Spin" altındaki model dönüşünü korur.
/// Hiyerarşi: kök (Rigidbody, SphereCollider) / Squash / Spin / model.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
public class MenuTemari : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [SerializeField] Transform squashPivot;
    [SerializeField] Transform spin;

    MenuPlayground playground;
    MenuPlaygroundSettings settings;
    Rigidbody rb;
    float radius;
    Vector3 axis = Vector3.up;
    float squash, squashVelocity;
    float grabDepth;
    Vector3 grabTarget;
    int contacts;

    public bool Grabbed { get; private set; }
    /// <summary>Yerde ve neredeyse duruyor mu (kendiliğinden itilebilir).</summary>
    public bool IsIdle => !Grabbed && contacts > 0 && rb.velocity.sqrMagnitude < 0.35f;
    public Rigidbody Body => rb;
    public float Squash => squash;

    public void Setup(MenuPlayground owner)
    {
        playground = owner;
        settings = owner.Settings;
        rb = GetComponent<Rigidbody>();
        radius = GetComponent<SphereCollider>().radius * transform.lossyScale.x;
        rb.maxAngularVelocity = 30f;
        // Hızlı düşüşte gövde bir fizik adımında zemine gömülmez, sekme korunur.
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    void OnDisable()
    {
        Grabbed = false;
        contacts = 0;
        squash = squashVelocity = 0f;
    }

    public void Launch(Vector3 velocity, Vector3 angular)
    {
        rb.velocity = velocity;
        rb.angularVelocity = angular;
    }

    /// <summary>Yuvarlanmaya başlatır: hız ve ona uyan dönüş.</summary>
    public void Push(Vector3 velocity)
    {
        velocity.y = 0f;
        rb.velocity = new Vector3(velocity.x, rb.velocity.y, velocity.z);
        rb.angularVelocity = Vector3.Cross(Vector3.up, velocity) / Mathf.Max(0.01f, radius);
    }

    // ------------------------------------------------------------------ fare

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left || playground == null) return;
        Grabbed = true;
        grabDepth = transform.position.z;
        grabTarget = transform.position;
        playground.RestoreMenuSelection();
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (!Grabbed || e.button != PointerEventData.InputButton.Left) return;
        Grabbed = false;
        rb.velocity = Vector3.ClampMagnitude(rb.velocity, settings.throwMaxSpeed);
    }

    void Update()
    {
        if (!Grabbed || !MenuPlayground.TryGetPointer(out Vector2 screen)) return;
        // Temari, tutulduğu derinlikteki dikey düzlemde imleci izler. İmleç zeminin altına inerse öne doğru gelir.
        Ray ray = playground.View.ScreenPointToRay(screen);
        float floor = playground.transform.position.y + radius;
        var plane = new Plane(Vector3.back, new Vector3(0f, 0f, grabDepth));
        if (plane.Raycast(ray, out float d)) grabTarget = ray.GetPoint(d);
        if (grabTarget.y < floor && new Plane(Vector3.up, new Vector3(0f, floor, 0f)).Raycast(ray, out d))
        {
            grabTarget = ray.GetPoint(d);
            grabDepth = Mathf.Clamp(grabTarget.z, settings.grabZ.x, settings.grabZ.y);
            grabTarget.z = grabDepth;
        }
        grabTarget.y = Mathf.Max(grabTarget.y, floor);
    }

    void FixedUpdate()
    {
        if (settings == null) return;
        if (!Grabbed) { KeepOffLens(); return; }
        Vector3 v = (grabTarget - rb.position) * settings.grabStiffness;
        rb.velocity = Vector3.ClampMagnitude(v, settings.grabMaxSpeed);
        rb.angularVelocity *= 0.96f;
    }

    /// <summary>Kameraya fazla yaklaşan Temari, duvar olmadan, yavaşlayıp kendi yuvarlanarak geri döner.</summary>
    void KeepOffLens()
    {
        float past = settings.frontSoftZ - playground.transform.InverseTransformPoint(rb.position).z;
        if (past <= 0f) return;
        Vector3 back = playground.transform.forward;
        float toward = Mathf.Max(0f, -Vector3.Dot(rb.velocity, back));
        rb.AddForce(back * (past * settings.frontPull + toward * settings.frontDamping), ForceMode.Acceleration);
    }

    // ------------------------------------------------------------------ yumuşak görünüm

    void OnCollisionEnter(Collision c)
    {
        contacts++;
        if (settings == null || c.contactCount == 0) return;
        Vector3 n = c.GetContact(0).normal;
        float hit = Mathf.Abs(Vector3.Dot(c.relativeVelocity, n));
        float target = Mathf.Min(hit * settings.squashPerSpeed, settings.maxSquash);
        if (target < 0.02f || target < Mathf.Abs(squash) * 0.7f) return;
        axis = n;
        squash = Mathf.Max(squash, 0f);
        // Yay, yaklaşık olarak "target" kadar ezilecek hızla başlar.
        squashVelocity = target * Mathf.Sqrt(settings.squashStiffness) * 1.6f;
    }

    void OnCollisionExit(Collision c) => contacts = Mathf.Max(0, contacts - 1);

    void LateUpdate()
    {
        if (settings == null || squashPivot == null || spin == null) return;
        float goal = 0f;
        float speed = rb.velocity.magnitude;
        if (contacts == 0 && speed > 3f && squash <= 0.01f)
        {
            axis = rb.velocity / speed;
            goal = -Mathf.Min((speed - 3f) * settings.stretchPerSpeed, settings.maxStretch);
        }
        float left = Mathf.Min(Time.deltaTime, 0.05f);
        while (left > 0f)
        {
            float dt = Mathf.Min(left, 1f / 120f);
            squashVelocity += ((goal - squash) * settings.squashStiffness - squashVelocity * settings.squashDamping) * dt;
            squash = Mathf.Clamp(squash + squashVelocity * dt, -settings.maxStretch, settings.maxSquash);
            left -= dt;
        }

        // Dünya eksenine göre ölçek; hacim korunur. Ezilirken temas noktası yerinde kalır.
        Quaternion q = Quaternion.FromToRotation(Vector3.up, axis);
        float along = 1f - squash, across = 1f / Mathf.Sqrt(along);
        squashPivot.rotation = q;
        squashPivot.localScale = new Vector3(across, along, across);
        Vector3 p = transform.position - axis * (Mathf.Max(0f, squash) * radius);
        // Sert inişte gövde bir an zemine girebilir; çizilen model (ezik ya da uzamış) zeminin üstünde kalır.
        if (playground.OverDeck(transform.position))
        {
            float half = radius * Mathf.Sqrt(along * along * axis.y * axis.y + across * across * (1f - axis.y * axis.y));
            p.y = Mathf.Max(p.y, playground.transform.position.y + half);
        }
        squashPivot.position = p;
        spin.localRotation = Quaternion.Inverse(q) * transform.rotation;
    }
}
