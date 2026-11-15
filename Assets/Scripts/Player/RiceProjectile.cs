using UnityEngine;

/// <summary>
/// Atýlan pirinç. Düz gider; ISlowable bir hedefe çarparsa onu yavaþlatýr,
/// duvara çarparsa ya da süresi dolarsa kaybolur. TemariRiceThrower oluþturur.
/// </summary>
public class RiceProjectile : MonoBehaviour
{
    float slowMultiplier;
    float slowSeconds;
    Transform owner;

    public void Launch(Vector3 velocity, float lifetime, float slowMultiplier, float slowSeconds, Transform owner)
    {
        this.slowMultiplier = slowMultiplier;
        this.slowSeconds = slowSeconds;
        this.owner = owner;

        Collider col = GetComponent<Collider>();
        if (col == null) col = gameObject.AddComponent<SphereCollider>();
        col.isTrigger = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.velocity = velocity;

        Destroy(gameObject, lifetime);
    }

    void OnTriggerEnter(Collider other)
    {
        // Atan topun kendisine çarpma.
        if (owner != null && other.transform.IsChildOf(owner)) return;

        ISlowable target = other.GetComponentInParent<ISlowable>();
        if (target != null) target.ApplySlow(slowMultiplier, slowSeconds);
        else if (other.isTrigger) return;   // diðer malzemelerin ve tabaðýn içinden geçer

        Destroy(gameObject);
    }
}