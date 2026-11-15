using System;
using UnityEngine;

/// <summary>
/// Kendi ekseninde dönen çubuklar: Temari'yi fizikle iter, hasar vermez.
/// Ýtme gücü dönüþ hýzýndan ve çarpma noktasýnýn merkeze uzaklýðýndan gelir.
/// Boþ bir objeye eklenir; çubuklar (ör. uzun Cube'lar) bu objenin çocuðu olur.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class SpinningChopsticks : MonoBehaviour
{
    [SerializeField] HazardSettings settings;

    /// <summary>Temari'ye çarptýðýnda çaðrýlýr (ses ve efekt için).</summary>
    public event Action TemariHit;

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        if (settings == null) Debug.LogError("SpinningChopsticks: Settings alaný boþ.", this);
    }

    void FixedUpdate()
    {
        if (settings == null) return;
        float angle = settings.chopstickSpinSpeed * Time.fixedDeltaTime;
        rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, angle, 0f));
    }

    void OnCollisionEnter(Collision collision)
    {
        // Ýtmeyi fizik motoru yapar; burada yalnýzca olay yayýnlanýr.
        if (collision.collider.GetComponentInParent<TemariController>() != null)
            TemariHit?.Invoke();
    }
}