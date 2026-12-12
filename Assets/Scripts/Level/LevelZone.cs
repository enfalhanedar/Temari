using UnityEngine;

/// <summary>
/// Leveldeki bir bölge. Objenin transform'u birim kutuyu (±1) ya da birim silindiri (XZ'de yarıçap 1, Y'de ±1)
/// dünyaya taşır; yani konum, dönüş ve ölçek bölgenin kendisidir (ölçek = yarı boyutlar, m).
/// Blender'daki ZONE_ empty'lerinden kurulur (Temari > Kitchen > Build Level): küp empty kutu, daire empty silindir olur.
/// Kendisi hiçbir şey yapmaz; ZoneConstraint, Checkpoint ve LevelNavMesh sorar. Collider değildir, fiziğe karışmaz.
/// </summary>
public class LevelZone : MonoBehaviour
{
    public enum Shape { Box, Cylinder }

    [SerializeField] Shape shape = Shape.Box;
    [Tooltip("Açıksa düşmanların yol ağı (LevelNavMesh) burayı yürünemez sayar; rotalar etrafından dolaşır.")]
    [SerializeField] bool blocksNavigation;

    public Shape ZoneShape => shape;
    public bool BlocksNavigation => blocksNavigation;

    /// <summary>Nokta bölgenin içinde mi?</summary>
    public bool Contains(Vector3 world)
    {
        Vector3 p = transform.InverseTransformPoint(world);
        if (Mathf.Abs(p.y) > 1f) return false;
        return shape == Shape.Box
            ? Mathf.Abs(p.x) <= 1f && Mathf.Abs(p.z) <= 1f
            : p.x * p.x + p.z * p.z <= 1f;
    }

    /// <summary>Bölgeyi dünyada saran kutu (silindir için dış kutusu): yol ağı düzenleyicisi için.</summary>
    public Matrix4x4 BoxMatrix => Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
    public Vector3 BoxSize
    {
        get
        {
            Vector3 s = transform.lossyScale;
            return new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)) * 2f;
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        Gizmos.color = blocksNavigation ? new Color(1f, 0.3f, 0.2f, 0.8f) : new Color(0.3f, 0.8f, 1f, 0.6f);
        Gizmos.matrix = transform.localToWorldMatrix;
        if (shape == Shape.Box) { Gizmos.DrawWireCube(Vector3.zero, Vector3.one * 2f); return; }
        const int segs = 32;
        for (int i = 0; i < segs; i++)
        {
            float a0 = i * Mathf.PI * 2f / segs, a1 = (i + 1) * Mathf.PI * 2f / segs;
            foreach (float y in new[] { -1f, 1f })
                Gizmos.DrawLine(new Vector3(Mathf.Cos(a0), y, Mathf.Sin(a0)), new Vector3(Mathf.Cos(a1), y, Mathf.Sin(a1)));
        }
    }
#endif
}
