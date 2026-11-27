using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç topağının uçuş hesabı. Uçuş (RiceProjectile) ve önizleme (RiceAimView) aynı adım fonksiyonunu
/// kullanır; böylece nişan alırken çizilen yol, topağın gerçekten izleyeceği yolun aynısıdır.
/// Topak Rigidbody kullanmaz: sabit adımlarla ilerler ve her adımda bir sphere cast ile çarpışma arar.
/// </summary>
public static class RiceTrajectory
{
    static readonly RaycastHit[] buffer = new RaycastHit[16];

    public static Vector3 Gravity(RiceSettings s) => Physics.gravity * s.gravityScale;

    /// <summary>
    /// Verilen noktaya ulaşan atış hızı. Uçuş süresi yatay mesafe / yatay hız; dikey hız da bu süreye göre bulunur.
    /// Böylece yakın atışlar alçak, uzak atışlar yüksek bir yay çizer ve topak her zaman hedefe varır.
    /// </summary>
    public static Vector3 Solve(Vector3 origin, Vector3 target, float horizontalSpeed, float minFlightTime, Vector3 gravity)
    {
        Vector3 d = target - origin;
        Vector3 flat = new Vector3(d.x, 0f, d.z);
        float t = Mathf.Max(minFlightTime, flat.magnitude / Mathf.Max(0.1f, horizontalSpeed));
        Vector3 v = flat / t;
        v.y = d.y / t - 0.5f * gravity.y * t;
        return v;
    }

    /// <summary>Topağı bir adım ilerletir. Bir şeye çarparsa true döner; konum çarpma anındaki merkezdir.</summary>
    public static bool Step(ref Vector3 position, ref Vector3 velocity, Vector3 gravity, float dt,
                            RiceSettings s, Transform ignore, out RaycastHit hit)
    {
        Vector3 next = position + velocity * dt + 0.5f * dt * dt * gravity;
        Vector3 delta = next - position;
        float length = delta.magnitude;
        if (length > 1e-5f && Cast(position, s.radius, delta / length, length, s.collisionMask, ignore, out hit))
        {
            position += delta / length * hit.distance;
            return true;
        }
        hit = default;
        position = next;
        velocity += gravity * dt;
        return false;
    }

    /// <summary>
    /// Yolu baştan sona hesaplar (önizleme için). points'e her adımın konumu eklenir.
    /// Bir şeye çarparsa true döner ve hit dolar.
    /// </summary>
    public static bool Simulate(Vector3 origin, Vector3 velocity, RiceSettings s, Transform ignore,
                                List<Vector3> points, out RaycastHit hit)
    {
        points.Clear();
        points.Add(origin);
        Vector3 g = Gravity(s);
        float dt = s.simulationStep;
        int steps = Mathf.CeilToInt(s.maxLifetime / dt);
        Vector3 p = origin, v = velocity;
        for (int i = 0; i < steps; i++)
        {
            bool hitSomething = Step(ref p, ref v, g, dt, s, ignore, out hit);
            points.Add(p);
            if (hitSomething) return true;
        }
        hit = default;
        return false;
    }

    /// <summary>
    /// Sphere cast; atanı (ignore), ve yavaşlatılamayan trigger'ları (malzemeler, tabak, ölüm bölgesi) yok sayar.
    /// Yavaşlatılabilir bir canlının trigger'ı (karides) ise hedef sayılır.
    /// </summary>
    public static bool Cast(Vector3 from, float radius, Vector3 direction, float distance, LayerMask mask,
                            Transform ignore, out RaycastHit best)
    {
        int n = Physics.SphereCastNonAlloc(from, radius, direction, buffer, distance, mask, QueryTriggerInteraction.Collide);
        best = default;
        float bestDistance = float.MaxValue;
        bool found = false;
        for (int i = 0; i < n; i++)
        {
            RaycastHit h = buffer[i];
            if (h.collider == null) continue;
            if (ignore != null && h.transform.IsChildOf(ignore)) continue;
            if (h.collider.isTrigger && h.collider.GetComponentInParent<ISlowable>() == null) continue;
            // Başlangıçta zaten temas varsa Unity noktayı (0,0,0) verir: topağın merkezi kullanılır.
            if (h.distance <= 0f) { h.point = from; h.normal = -direction; }
            if (h.distance < bestDistance) { bestDistance = h.distance; best = h; found = true; }
        }
        return found;
    }

    public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
