using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Soya sosu damlacıkları (yalnızca görsel): sıçrama ve damlama. GameObject kullanılmaz; damlacıklar GPU instancing
/// ile çizilir. Uçarken hız yönünde hafifçe uzar; sosa düşen damlacık yüzeyde küçük bir çukur açıp kaybolur,
/// zemine düşen damlacık yassılır, kısa süre kalır ve küçülerek kaybolur. Collider ve Rigidbody yoktur.
/// SoySauceSurface tarafından sahiplenilir ve güncellenir.
/// </summary>
public class SoyDroplets
{
    const int Batch = 1023;

    readonly SoySauceSettings settings;
    readonly Mesh mesh;
    readonly Vector3[] pos, vel;
    readonly float[] size, rest;
    readonly bool[] landed;
    readonly Matrix4x4[] matrices = new Matrix4x4[Batch];
    int count;

    public int Count => count;

    public SoyDroplets(SoySauceSettings settings)
    {
        this.settings = settings;
        int max = Mathf.Max(1, settings.maxDroplets);
        pos = new Vector3[max]; vel = new Vector3[max];
        size = new float[max]; rest = new float[max];
        landed = new bool[max];
        mesh = BuildMesh();
    }

    public void Spawn(Vector3 position, Vector3 velocity, float diameter)
    {
        if (count >= pos.Length) return;
        pos[count] = position; vel[count] = velocity; size[count] = diameter;
        rest[count] = 0f; landed[count] = false;
        count++;
    }

    /// <summary>Sosun içine düşen damlacık surface'e çukur olarak aktarılır. ignore: topun Rigidbody'si.</summary>
    public void Update(float dt, SoySauceSurface surface, Rigidbody ignore)
    {
        if (dt <= 0f) return;
        Vector3 g = Physics.gravity;
        for (int i = count - 1; i >= 0; i--)
        {
            if (!landed[i])
            {
                vel[i] += g * dt;
                Vector3 step = vel[i] * dt;
                Vector3 next = pos[i] + step;

                // Kasenin sıvı bölgesinde: (görünmez kase collider'ı yerine) sos yüzeyine düşer.
                if (surface != null && surface.InsideLiquid(next))
                {
                    if (vel[i].y < 0f && next.y <= surface.HeightAt(next))
                    {
                        surface.AddImpulse(next, -settings.dropletRipple * Mathf.Clamp01(size[i] / 0.02f));
                        Remove(i);
                    }
                    else pos[i] = next;
                    continue;
                }

                float reach = step.magnitude + 0.005f;
                if (reach > 0.005f && Physics.Raycast(pos[i], step.normalized, out RaycastHit hit, reach, ~0, QueryTriggerInteraction.Ignore)
                    && (ignore == null || hit.rigidbody != ignore))
                {
                    pos[i] = hit.point + hit.normal * size[i] * 0.12f;
                    vel[i] = hit.normal;   // yassılma yönü olarak saklanır
                    landed[i] = true;
                }
                else pos[i] = next;
                if (pos[i].y < -100f) Remove(i);
            }
            else if ((rest[i] += dt) >= settings.dropletRestSeconds + 0.3f) Remove(i);
        }
    }

    void Remove(int i)
    {
        count--;
        pos[i] = pos[count]; vel[i] = vel[count]; size[i] = size[count];
        rest[i] = rest[count]; landed[i] = landed[count];
    }

    public void Draw()
    {
        if (count == 0 || settings.dropletMaterial == null) return;
        int n = 0;
        for (int i = 0; i < count; i++)
        {
            float s = size[i];
            if (!landed[i])
            {
                // Hız yönünde hafif uzama (ağır, yoğun sıvı: fazla değil).
                float speed = vel[i].magnitude;
                Quaternion q = speed > 0.01f ? Quaternion.LookRotation(vel[i] / speed) : Quaternion.identity;
                float stretch = Mathf.Min(1.9f, 1f + speed * 0.12f);
                matrices[n++] = Matrix4x4.TRS(pos[i], q, new Vector3(s, s, s * stretch) / Mathf.Sqrt(stretch));
            }
            else
            {
                // Yassı leke; süre bitince küçülerek kaybolur.
                float fade = 1f - Mathf.Clamp01((rest[i] - settings.dropletRestSeconds) / 0.3f);
                Quaternion q = Quaternion.FromToRotation(Vector3.up, vel[i]);
                matrices[n++] = Matrix4x4.TRS(pos[i], q, new Vector3(s * 1.7f, s * 0.3f, s * 1.7f) * fade);
            }
            if (n == Batch) { Flush(n); n = 0; }
        }
        if (n > 0) Flush(n);
    }

    void Flush(int n) =>
        Graphics.DrawMeshInstanced(mesh, 0, settings.dropletMaterial, matrices, n, null, ShadowCastingMode.Off, false);

    public void Clear() => count = 0;

    /// <summary>Çapı 1 olan, hafif düzensiz düşük poligonlu küre (bir kez üretilir).</summary>
    static Mesh BuildMesh()
    {
        const int lat = 6, lon = 10;
        var v = new Vector3[(lat + 1) * (lon + 1)];
        var tris = new int[lat * lon * 6];
        int k = 0;
        for (int y = 0; y <= lat; y++)
            for (int x = 0; x <= lon; x++)
            {
                float a = y / (float)lat * Mathf.PI, b = x / (float)lon * Mathf.PI * 2f;
                v[y * (lon + 1) + x] = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b)) * 0.5f;
            }
        for (int y = 0; y < lat; y++)
            for (int x = 0; x < lon; x++)
            {
                int i0 = y * (lon + 1) + x, i1 = i0 + 1, i2 = i0 + lon + 1, i3 = i2 + 1;
                tris[k++] = i0; tris[k++] = i1; tris[k++] = i2;
                tris[k++] = i1; tris[k++] = i3; tris[k++] = i2;
            }
        // Yüzler dışa baksın: ortadaki bir üçgenle kontrol edilir, gerekirse hepsi çevrilir.
        int t0 = (lat / 2 * lon) * 6;
        Vector3 p0 = v[tris[t0]], p1 = v[tris[t0 + 1]], p2 = v[tris[t0 + 2]];
        if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), p0 + p1 + p2) < 0f)
            for (int i = 0; i < tris.Length; i += 3) { int s = tris[i + 1]; tris[i + 1] = tris[i + 2]; tris[i + 2] = s; }
        var m = new Mesh { name = "SoyDroplet", vertices = v, triangles = tris };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
