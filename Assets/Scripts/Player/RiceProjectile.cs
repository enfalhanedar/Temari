using UnityEngine;

/// <summary>
/// Atılan pirinç topağı. Yerçekimiyle yay çizer; RiceTrajectory'nin adımlarıyla ilerler (önizlemeyle birebir aynı yol).
/// Yavaşlatılabilir bir hedefe çarparsa onu yavaşlatır; bir yüzeye çarparsa ya da süresi dolarsa kaybolur.
/// Collider ve Rigidbody kullanmaz. TemariRiceThrower oluşturur.
/// </summary>
public class RiceProjectile : MonoBehaviour
{
    /// <summary>
    /// Pirinç bir şeye çarpıp kaybolunca çağrılır (ses ve efekt için): çarpma noktası ve
    /// yavaşlatılabilir bir hedefe (karides, wasabi) çarpıp çarpmadığı.
    /// </summary>
    public static event System.Action<Vector3, bool> Hit;

    RiceSettings settings;
    Transform owner;
    Vector3 position, previous, velocity, gravity;
    float accumulator, age;

    public void Launch(Vector3 origin, Vector3 launchVelocity, RiceSettings riceSettings, Transform thrower)
    {
        settings = riceSettings;
        owner = thrower;
        position = previous = origin;
        velocity = launchVelocity;
        gravity = RiceTrajectory.Gravity(settings);
        transform.position = origin;

        // Hazır küre ya da modelle gelen fizik bileşenleri kaldırılır: çarpışmayı topak kendisi hesaplar.
        foreach (Collider c in GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (Rigidbody r in GetComponentsInChildren<Rigidbody>()) Destroy(r);
    }

    void Update()
    {
        if (settings == null) return;
        float step = settings.simulationStep;
        accumulator += Time.deltaTime;
        while (accumulator >= step)
        {
            accumulator -= step;
            age += step;
            previous = position;
            if (RiceTrajectory.Step(ref position, ref velocity, gravity, step, settings, owner, out RaycastHit hit))
            {
                Impact(hit);
                return;
            }
            if (age >= settings.maxLifetime) { Destroy(gameObject); return; }
        }
        // Adımlar arasında yumuşak görünsün diye iki adım arası çizilir.
        transform.position = Vector3.Lerp(previous, position, accumulator / step);
        if (velocity.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(velocity);
    }

    void Impact(RaycastHit hit)
    {
        ISlowable target = hit.collider.GetComponentInParent<ISlowable>();
        if (target != null) target.ApplySlow(settings.slowMultiplier, settings.slowSeconds);
        Hit?.Invoke(hit.point, target != null);
        Destroy(gameObject);
    }
}
