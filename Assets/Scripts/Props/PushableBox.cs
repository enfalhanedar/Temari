using System;
using UnityEngine;

/// <summary>
/// Topun itebildiği kutu (ör. masu). Basamak yapmak için bir kenara itilir.
/// - Kontrollü itme: top yandan iterken kutu, değilen yüzün ekseninde düz bir çizgide, en fazla boxPushSpeed hızla
///   kayar; bırakınca kısa sürede durur. Ağırdır: topun çarpması onu zıplatmaz. Üstünde duran top kutuyu itmez.
/// - Devrilmez ve dönmez (rotasyon kilitli): basamak olarak her zaman düz durur.
/// - Tezgâhtan düşerse kısa bir süre sonra başlangıç yerine döner; oyuncu sıkışıp kalmaz.
/// Kurulum: Temari > Kitchen > Build Level (GP_MasuBox_ objelerinden üretir). Ses ve efekt olayları dinler.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class PushableBox : MonoBehaviour
{
    [SerializeField] PropSettings settings;

    /// <summary>İtilmeye başlandığında.</summary>
    public event Action PushStarted;
    /// <summary>Düşüp başlangıç yerine döndüğünde.</summary>
    public event Action Respawned;

    Rigidbody rb;
    BoxCollider box;
    Vector3 homePosition;
    Quaternion homeRotation;
    Vector3 pushTarget;     // bu fizik adımında istenen yatay hız
    bool pushedThisStep, pushedLastStep;
    float fallenTimer;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        box = GetComponent<BoxCollider>();
        homePosition = transform.position;
        homeRotation = transform.rotation;
        if (settings == null) { Debug.LogError("PushableBox: Settings alanı boş.", this); return; }

        rb.mass = settings.boxMass;
        rb.useGravity = true;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.constraints = RigidbodyConstraints.FreezeRotation;
        box.sharedMaterial = new PhysicMaterial("PushableBox")
        {
            dynamicFriction = settings.boxFriction,
            staticFriction = settings.boxFriction,
            bounciness = 0f,
            frictionCombine = PhysicMaterialCombine.Minimum,
            bounceCombine = PhysicMaterialCombine.Minimum,
        };
    }

    void OnCollisionStay(Collision c)
    {
        if (settings == null || c.rigidbody == null) return;
        var temari = c.rigidbody.GetComponent<TemariController>();
        if (temari == null) return;
        // Üstünde duruyorsa itmez: temas normali dikse (üst yüz) itme yoktur. Yükseklik eşiği kullanılmaz;
        // alçak bir kenardan (ör. tabak) yandan iten top da kutuyu itebilsin.
        bool side = false;
        for (int i = 0; i < c.contactCount; i++)
            if (Mathf.Abs(c.GetContact(i).normal.y) < 0.6f) { side = true; break; }
        if (!side) return;

        // Yön: topun değdiği yüzün eksenine kilitli (kutu düz bir çizgide kayar, yana kaçmaz).
        Vector3 toBox = transform.position - temari.transform.position;
        Vector3 axis = Mathf.Abs(toBox.x) > Mathf.Abs(toBox.z)
            ? new Vector3(Mathf.Sign(toBox.x), 0f, 0f)
            : new Vector3(0f, 0f, Mathf.Sign(toBox.z));
        // Niyet: kutuya dayanan topun hızı ~0 olduğundan oyuncunun yön girdisi esastır (tam girdi = boxPushSpeed).
        // Çarpma anındaki hız da sayılır: hızla gelen top kutuyu hemen kaydırır.
        Vector3 v = temari.PreStepVelocity;
        float toward = Mathf.Max(Vector3.Dot(new Vector3(v.x, 0f, v.z), axis),
                                 Vector3.Dot(temari.MoveIntent, axis) * settings.boxPushSpeed);
        if (toward <= 0.3f) return;
        pushTarget = axis * Mathf.Min(toward, settings.boxPushSpeed);
        pushedThisStep = true;
    }

    void FixedUpdate()
    {
        if (settings == null) return;
        float dt = Time.fixedDeltaTime;
        Vector3 vel = Velocity;
        Vector3 horizontal = new Vector3(vel.x, 0f, vel.z);

        if (pushedThisStep)
        {
            if (!pushedLastStep) PushStarted?.Invoke();
            horizontal = Vector3.MoveTowards(horizontal, pushTarget, settings.boxPushAcceleration * dt);
        }
        else
        {
            horizontal = Vector3.MoveTowards(horizontal, Vector3.zero, settings.boxIdleBraking * dt);
        }
        if (horizontal.magnitude > settings.boxPushSpeed) horizontal = horizontal.normalized * settings.boxPushSpeed;
        Velocity = new Vector3(horizontal.x, vel.y, horizontal.z);
        pushedLastStep = pushedThisStep;
        pushedThisStep = false;

        // Düştüyse yerine dön.
        if (transform.position.y < homePosition.y - settings.boxResetDepth)
        {
            fallenTimer += dt;
            if (fallenTimer >= settings.boxResetDelay) ResetToHome();
        }
        else fallenTimer = 0f;
    }

    /// <summary>Kutuyu başlangıç yerine koyar (level yeniden yüklenmeden).</summary>
    public void ResetToHome()
    {
        Velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = homePosition;
        rb.rotation = homeRotation;
        transform.SetPositionAndRotation(homePosition, homeRotation);
        fallenTimer = 0f;
        Respawned?.Invoke();
    }

    // Unity 6'da Rigidbody.velocity'nin adı linearVelocity oldu; ikisinde de derlenir.
    Vector3 Velocity
    {
#if UNITY_6000_0_OR_NEWER
        get => rb.linearVelocity;
        set => rb.linearVelocity = value;
#else
        get => rb.velocity;
        set => rb.velocity = value;
#endif
    }
}
