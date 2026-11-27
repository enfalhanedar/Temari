using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç topağının zemin, rampa, duvar gibi yüzeylere yapışması. Görünüm canlılardakiyle aynıdır: tam isabet
/// noktasında yüzeyin açısına oturan, ezilip yayılmış, hacimli bir pirinç kütlesi (RiceCluster). Kütle çarptığı
/// objeye bağlanır (dönen chopstick'te onunla döner) ve süresi dolunca küçülerek kaybolur.
/// - Yataya yakın bir yüzeydeyse yapışkan birikinti olur: üstünden geçen düşmanları yavaşlatır, Temari etkilenmez.
/// - RiceCling'i olmayan bir canlıya çarparsa daha küçük olur ve yavaşlatma süresi kadar kalır.
/// RiceProjectile oluşturur; aynı anda en fazla settings.maxSplats leke bulunur.
/// </summary>
public class RiceSplat : MonoBehaviour
{
    static readonly List<RiceSplat> active = new List<RiceSplat>();
    static readonly Collider[] overlap = new Collider[16];
    const float PuddleTick = 0.15f;

    RiceSettings settings;
    Transform follow;
    Vector3 localPosition;
    RiceCluster mass;
    bool puddle;
    float age, life, tick;

    public bool IsPuddle => puddle;

    public static RiceSplat Spawn(RiceSettings settings, RaycastHit hit, bool onTarget)
    {
        while (active.Count >= settings.maxSplats)
        {
            RiceSplat oldest = active[0];
            active.RemoveAt(0);
            if (oldest != null) Destroy(oldest.gameObject);
        }
        var splat = new GameObject("RiceSplat").AddComponent<RiceSplat>();
        splat.Init(settings, hit, onTarget);
        active.Add(splat);
        return splat;
    }

    void Init(RiceSettings s, RaycastHit hit, bool onTarget)
    {
        settings = s;
        float size = s.radius * s.splatSize * (onTarget ? s.targetSplatScale : 1f);
        life = onTarget ? Mathf.Max(0.5f, s.slowSeconds) : s.splatSeconds;

        // Sphere cast'in temas normali kenarlarda eğik çıkabilir: yüzeyin kendi noktası ve normali alınır.
        Vector3 point = hit.point;
        Vector3 normal = hit.normal.sqrMagnitude > 0.5f ? hit.normal.normalized : Vector3.up;
        if (hit.collider.Raycast(new Ray(point + normal * 0.3f, -normal), out RaycastHit face, 0.6f))
        {
            point = face.point;
            normal = face.normal;
        }
        puddle = !onTarget && normal.y >= s.puddleMinUpDot;

        transform.position = point;
        follow = hit.collider.transform;
        localPosition = follow.InverseTransformPoint(point);
        var surface = new RiceColliderSurface(hit.collider, normal, size * 0.5f);
        mass = RiceCluster.Create(s, surface, point, normal, follow, size, life);
    }

    void OnDestroy()
    {
        active.Remove(this);
        // Sınır yüzünden erken kaldırılan lekenin kütlesi de küçülerek kaybolur.
        if (mass != null) mass.Vanish();
    }

    void LateUpdate()
    {
        // Yapıştığı obje yok olduysa leke de kalkar.
        if (follow == null) { Destroy(gameObject); return; }
        transform.position = follow.TransformPoint(localPosition);

        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }
        if (puddle) SlowEnemies();
    }

    void SlowEnemies()
    {
        tick -= Time.deltaTime;
        if (tick > 0f) return;
        tick = PuddleTick;
        int n = Physics.OverlapSphereNonAlloc(transform.position, settings.puddleRadius, overlap,
                                              settings.collisionMask, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            ISlowable target = overlap[i].GetComponentInParent<ISlowable>();
            if (target == null || target is TemariController) continue;     // Temari pirinçten etkilenmez
            target.ApplySlow(settings.puddleSlowMultiplier, settings.puddleSlowLinger);
        }
    }
}
