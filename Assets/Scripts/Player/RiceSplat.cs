using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç topağının çarptığı yere yapışan leke. Çarpınca yayılır ve jöle gibi sallanıp oturur, süresi dolunca
/// küçülüp kaybolur. Çarptığı objeyle birlikte hareket eder (dönen chopstick, kaçan karides) ama onun
/// ölçeğinden etkilenmez.
/// - Yataya yakın bir yüzeydeyse yapışkan birikinti olur: üstünden geçen düşmanları yavaşlatır, Temari etkilenmez.
/// - Bir canlıya yapışırsa daha küçük olur ve yavaşlatma süresi kadar üzerinde kalır.
/// RiceProjectile oluşturur; aynı anda en fazla settings.maxSplats leke bulunur.
/// </summary>
public class RiceSplat : MonoBehaviour
{
    static readonly List<RiceSplat> active = new List<RiceSplat>();
    static readonly Collider[] overlap = new Collider[16];
    const float FadeSeconds = 0.4f;
    const float PuddleTick = 0.15f;

    RiceSettings settings;
    Transform follow;
    Vector3 localPosition;
    Quaternion localRotation;
    Transform visual;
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
        Vector3 normal = hit.normal.sqrMagnitude > 0.5f ? hit.normal.normalized : Vector3.up;
        float size = s.radius * s.splatSize * (onTarget ? s.targetSplatScale : 1f);
        life = onTarget ? Mathf.Max(0.5f, s.slowSeconds) : s.splatSeconds;
        puddle = !onTarget && normal.y >= s.puddleMinUpDot;

        Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        transform.SetPositionAndRotation(hit.point, rotation);
        follow = hit.collider.transform;
        localPosition = follow.InverseTransformPoint(hit.point);
        localRotation = Quaternion.Inverse(follow.rotation) * rotation;

        // Görsel: yassı bir ana topak ve çevresine saçılmış birkaç pirinç tanesi (el yapımı, düzensiz görünüm).
        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);
        AddBlob(Vector3.up * size * 0.08f, new Vector3(size, size * 0.32f, size * Random.Range(0.8f, 0.95f)));
        int grains = onTarget ? 2 : 5;
        for (int i = 0; i < grains; i++)
        {
            float angle = (i + Random.Range(-0.3f, 0.3f)) / grains * Mathf.PI * 2f;
            float distance = size * Random.Range(0.5f, 0.72f);
            Vector3 p = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance + Vector3.up * size * 0.04f;
            float g = size * Random.Range(0.12f, 0.18f);
            AddBlob(p, new Vector3(g, g * 0.55f, g * 1.6f), Quaternion.Euler(0f, Random.Range(0f, 180f), 0f));
        }
        Animate();
    }

    void AddBlob(Vector3 position, Vector3 scale) => AddBlob(position, scale, Quaternion.identity);

    void AddBlob(Vector3 position, Vector3 scale, Quaternion rotation)
    {
        GameObject blob = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(blob.GetComponent<Collider>());
        blob.transform.SetParent(visual, false);
        blob.transform.localPosition = position;
        blob.transform.localRotation = rotation;
        blob.transform.localScale = scale;
        var r = blob.GetComponent<Renderer>();
        if (settings.riceMaterial != null) r.sharedMaterial = settings.riceMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void OnDestroy() => active.Remove(this);

    void LateUpdate()
    {
        // Yapıştığı obje yok olduysa (toplanan karides) leke de kalkar.
        if (follow == null) { Destroy(gameObject); return; }
        transform.SetPositionAndRotation(follow.TransformPoint(localPosition), follow.rotation * localRotation);

        age += Time.deltaTime;
        if (age >= life) { Destroy(gameObject); return; }
        Animate();
        if (puddle) SlowEnemies();
    }

    /// <summary>Çarpınca basık ve geniş başlar, yaylanarak oturur; sonunda küçülerek kaybolur.</summary>
    void Animate()
    {
        float settle = Mathf.Clamp01(age / settings.splatSettleSeconds);
        float ease = 1f - (1f - settle) * (1f - settle);
        float wobble = Mathf.Sin(age * 30f) * (1f - settle) * 0.3f;
        float spread = Mathf.Lerp(1.3f, 1f, ease) + wobble * 0.25f;
        float height = Mathf.Lerp(0.45f, 1f, ease) - wobble * 0.4f;
        float fade = Mathf.Clamp01((life - age) / FadeSeconds);
        visual.localScale = new Vector3(spread, height, spread) * fade;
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
