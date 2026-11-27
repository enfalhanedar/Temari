using UnityEngine;

/// <summary>
/// Atılan pirinç topağı. Yerçekimiyle yay çizer; RiceTrajectory'nin adımlarıyla ilerler (önizlemeyle birebir aynı yol).
/// Uçarken yumuşak bir topak gibi davranır: fırlarken basılır, hızına göre gidiş yönünde uzar, havada titrer.
/// Çarptığı yere RiceSplat olarak yapışır. Canlıya çarparsa onun tepkisi çağrılır (IRiceTarget), yoksa
/// yalnızca yavaşlatılır (ISlowable). Collider ve Rigidbody kullanmaz. TemariRiceThrower oluşturur.
/// </summary>
public class RiceProjectile : MonoBehaviour
{
    /// <summary>
    /// Pirinç bir şeye çarpınca çağrılır (ses ve efekt için): çarpma noktası ve
    /// bir canlıya (karides, wasabi) çarpıp çarpmadığı.
    /// </summary>
    public static event System.Action<Vector3, bool> Hit;

    RiceSettings settings;
    Transform owner;
    Transform visual;
    Vector3 visualScale = Vector3.one;
    Vector3 position, previous, velocity, gravity;
    float accumulator, age;

    /// <param name="model">Squash & stretch uygulanacak görsel (kökün alt objesi). Kök hep gidiş yönüne bakar.</param>
    public void Launch(Vector3 origin, Vector3 launchVelocity, RiceSettings riceSettings, Transform thrower, Transform model)
    {
        settings = riceSettings;
        owner = thrower;
        visual = model;
        if (visual != null) visualScale = visual.localScale;
        position = previous = origin;
        velocity = launchVelocity;
        gravity = RiceTrajectory.Gravity(settings);
        transform.SetPositionAndRotation(origin, Quaternion.LookRotation(launchVelocity.sqrMagnitude > 1e-4f ? launchVelocity : Vector3.forward));

        // Hazır küre ya da modelle gelen fizik bileşenleri kaldırılır: çarpışmayı topak kendisi hesaplar.
        foreach (Collider c in GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (Rigidbody r in GetComponentsInChildren<Rigidbody>()) Destroy(r);
        Squish(0f);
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
        Squish(age + accumulator);
    }

    /// <summary>
    /// Gidiş yönünde (yerel Z) uzama, diğer eksenlerde incelme; hacim korunur.
    /// Fırlarken önce basılır, sonra hıza göre uzar; titreme zamanla söner.
    /// </summary>
    void Squish(float t)
    {
        if (visual == null) return;
        float stretch = Mathf.Min(settings.maxStretch, 1f + velocity.magnitude * settings.stretchPerSpeed);
        if (t < settings.launchSquashSeconds)
        {
            float k = t / settings.launchSquashSeconds;
            stretch = Mathf.Lerp(1f - settings.launchSquash, stretch, k * k);
        }
        stretch += Mathf.Sin(t * settings.wobbleFrequency) * settings.wobbleAmount * Mathf.Exp(-t * 2f);
        stretch = Mathf.Max(0.3f, stretch);
        float thin = 1f / Mathf.Sqrt(stretch);
        visual.localScale = Vector3.Scale(visualScale, new Vector3(thin, thin, stretch));
    }

    void Impact(RaycastHit hit)
    {
        IRiceTarget reactive = hit.collider.GetComponentInParent<IRiceTarget>();
        ISlowable slowable = hit.collider.GetComponentInParent<ISlowable>();
        bool onTarget = reactive != null || slowable != null;

        // Canlılarda gövdeye tutunan 3D küme, yüzeylerde yassı leke. Küme tepkiden önce eklenir ki
        // tepki (ör. karidesin yapışması) kümenin süresini uzatabilsin.
        RiceCling cling = hit.collider.GetComponentInParent<RiceCling>();
        if (cling != null) cling.AddCluster(hit.point, velocity, settings, settings.slowSeconds);
        else RiceSplat.Spawn(settings, hit, onTarget);

        if (reactive != null) reactive.OnRiceHit(settings);
        else if (slowable != null) slowable.ApplySlow(settings.slowMultiplier, settings.slowSeconds);
        Hit?.Invoke(hit.point, onTarget);
        Destroy(gameObject);
    }
}
