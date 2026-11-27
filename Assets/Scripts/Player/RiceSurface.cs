using UnityEngine;

/// <summary>
/// Pirinç kütlesinin (RiceCluster) oturacağı yüzey: verilen noktanın yüzeydeki karşılığını ve normalini verir.
/// Canlılarda gövde nokta bulutu (RiceCling.Surface), zemin ve diğer yüzeylerde collider (RiceColliderSurface).
/// </summary>
public interface IRiceSurface
{
    /// <summary>Noktanın yüzeydeki karşılığı. Yüzey orada bitiyorsa (kenar, boşluk) false.</summary>
    bool Project(Vector3 world, out Vector3 point, out Vector3 normal);
}

/// <summary>
/// Çarpılan collider'ın yüzeyi (zemin, rampa, duvar, chopstick...). Nokta, çarpma normali boyunca yalnızca o
/// collider'a atılan bir ışınla yüzeye oturtulur; kısa erimli olduğu için kütle kenarlardan aşağı sarkmaz,
/// başka objelere taşmaz.
/// </summary>
public class RiceColliderSurface : IRiceSurface
{
    readonly Collider collider;
    readonly Vector3 up;
    readonly float reach;

    public RiceColliderSurface(Collider collider, Vector3 normal, float reach)
    {
        this.collider = collider;
        up = normal.sqrMagnitude > 1e-6f ? normal.normalized : Vector3.up;
        this.reach = Mathf.Max(0.05f, reach);
    }

    public bool Project(Vector3 world, out Vector3 point, out Vector3 normal)
    {
        if (collider != null && collider.Raycast(new Ray(world + up * reach, -up), out RaycastHit hit, reach * 2f))
        {
            point = hit.point;
            normal = hit.normal;
            return true;
        }
        point = world;
        normal = up;
        return false;
    }
}
