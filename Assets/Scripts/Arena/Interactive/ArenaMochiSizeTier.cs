using UnityEngine;

/// <summary>
/// SE417 arenası: büyük mochi daha yükseğe zıplatır. Mevcut MochiBounce (animasyon, un bulutu, Bounced olayı) aynen
/// kullanılır; yalnız MochiBounce.HeightScale kancası ayarlanır. Kademe, transform ölçeğine değil görselin gerçek
/// yatay boyutuna (renderer sınırları) göre seçilir. Değerler ArenaInteractivePropSettings'tedir (geçici).
/// Kurulum: Temari > SE417 > Interactive > Setup (MochiBounce taşıyan collider'lara eklenir).
/// </summary>
[RequireComponent(typeof(MochiBounce))]
public class ArenaMochiSizeTier : MonoBehaviour
{
    [SerializeField] ArenaInteractivePropSettings settings;

    /// <summary>Ölçülen görsel boyutu (m) ve seçilen çarpan; test ve Inspector için.</summary>
    public float MeasuredSize { get; private set; }
    public float AppliedScale { get; private set; } = 1f;

    void Start()
    {
        var bounce = GetComponent<MochiBounce>();
        MeasuredSize = VisualSize(bounce.Visual, GetComponent<Collider>());
        AppliedScale = ScaleFor(settings, MeasuredSize);
        bounce.HeightScale = AppliedScale;
    }

    public static float ScaleFor(ArenaInteractivePropSettings s, float size)
    {
        if (s == null || s.mochiTierHeightScale == null || s.mochiTierHeightScale.Length == 0) return 1f;
        var max = s.mochiTierMaxSize ?? new float[0];
        for (int i = 0; i < max.Length && i < s.mochiTierHeightScale.Length; i++)
            if (size < max[i]) return s.mochiTierHeightScale[i];
        return s.mochiTierHeightScale[Mathf.Min(max.Length, s.mochiTierHeightScale.Length - 1)];
    }

    /// <summary>Görselin (LOD0 ya da tüm) renderer'larının yatay en büyük boyutu; yoksa collider.</summary>
    public static float VisualSize(Transform visual, Collider fallback)
    {
        Bounds b = default;
        bool has = false;
        if (visual != null)
        {
            var lod = visual.GetComponent<LODGroup>();
            Renderer[] rs = lod != null && lod.GetLODs().Length > 0 ? lod.GetLODs()[0].renderers : visual.GetComponentsInChildren<Renderer>();
            foreach (var r in rs)
            {
                if (r == null || r is ParticleSystemRenderer) continue;
                if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
            }
        }
        if (!has && fallback != null) { b = fallback.bounds; has = true; }
        return has ? Mathf.Max(b.size.x, b.size.z) : 0f;
    }
}
