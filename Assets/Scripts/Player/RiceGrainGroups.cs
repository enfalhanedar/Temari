using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pirinç mesh'inin tane gruplaması: aynı alt mesh'te üçgenle bağlı ya da aynı konumda (dikiş) duran köşeler tek grup olur.
/// Gruplar köşe sırasında ilk görülüşe göre numaralanır. Çağıranlar rastgele değerleri bu sırayla dağıttığı için
/// sıra değişirse görünüm değişir. Soya kaplaması, nehir boyaması ve yumuşak gövde taneleri bunu kullanır.
/// </summary>
public static class RiceGrainGroups
{
    public enum CoreMode
    {
        /// <summary>Alt mesh 0 yalnız birden çok alt mesh varsa çekirdektir; her çekirdek köşe kendi grubudur (soya, nehir).</summary>
        SeparateIfMultiSubmesh,
        /// <summary>Alt mesh 0 her zaman çekirdektir; çekirdek köşeler gruba girmez, -1 alır (yumuşak gövde).</summary>
        ExcludeSubmesh0,
    }

    /// <summary>Köşe başına grup indeksini döndürür; <paramref name="centers"/> her grubun köşe ortalamasıdır.</summary>
    public static int[] Build(Mesh mesh, Vector3[] verts, CoreMode mode, out Vector3[] centers)
    {
        int count = verts.Length;
        var parent = new int[count];
        for (int i = 0; i < count; i++) parent[i] = i;
        int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
        void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }

        bool coreSubmesh = mode == CoreMode.ExcludeSubmesh0 || mesh.subMeshCount > 1;
        var core = new bool[count];
        for (int s = 0; s < mesh.subMeshCount; s++)
        {
            int[] tris = mesh.GetTriangles(s);
            if (s == 0 && coreSubmesh) { foreach (int t in tris) core[t] = true; continue; }
            for (int i = 0; i < tris.Length; i += 3) { Union(tris[i], tris[i + 1]); Union(tris[i + 1], tris[i + 2]); }
        }
        // Dikiş köşeleri (aynı konum, farklı normal/UV) birleştirilir.
        var weld = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < count; i++)
        {
            if (core[i]) continue;
            Vector3Int key = Vector3Int.RoundToInt(verts[i] * 10000f);
            if (weld.TryGetValue(key, out int j)) Union(i, j); else weld[key] = i;
        }

        bool separateCore = mode == CoreMode.SeparateIfMultiSubmesh;
        var group = new int[count];
        var rootToGroup = new Dictionary<int, int>();
        var sums = new List<Vector3>();
        var counts = new List<int>();
        for (int i = 0; i < count; i++)
        {
            int root;
            if (core[i])
            {
                if (!separateCore) { group[i] = -1; continue; }
                root = -1 - i;
            }
            else root = Find(i);
            if (!rootToGroup.TryGetValue(root, out int g))
            {
                g = sums.Count; rootToGroup[root] = g;
                sums.Add(Vector3.zero); counts.Add(0);
            }
            group[i] = g;
            sums[g] += verts[i]; counts[g]++;
        }

        centers = new Vector3[sums.Count];
        for (int g = 0; g < centers.Length; g++) centers[g] = sums[g] / counts[g];
        return group;
    }
}
