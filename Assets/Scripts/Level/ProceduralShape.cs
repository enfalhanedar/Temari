using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Inspector'daki ayarlardan mesh üreten şekillerin ortak temeli (ör. WoodTerrain).
/// - Ayar değişince Editor'de anında yeniden üretilir.
/// - Mesh ve collider sahne dosyasına kaydedilmez; sahne her açıldığında yeniden üretilir.
/// - Collider tek parça bir yüzeydir; parça birleşim yerlerinde top takılmaz.
/// Renkler MeshRenderer'daki Materials listesinden gelir (sırası her şeklin açıklamasında yazar).
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
public abstract class ProceduralShape : MonoBehaviour
{
    Mesh visualMesh;
    Mesh colliderMesh;

    void OnEnable() => Rebuild();

#if UNITY_EDITOR
    void OnValidate()
    {
        // OnValidate içinde collider değiştirmek Unity uyarısı verir; bir sonraki Editor karesinde üret.
        UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null && isActiveAndEnabled) Rebuild();
        };
    }
#endif

    void OnDestroy()
    {
        Release(visualMesh);
        Release(colliderMesh);
    }

    /// <summary>Mesh'i ve collider'ı ayarlardan yeniden üretir.</summary>
    public void Rebuild()
    {
        var data = new MeshData();
        Build(data);

        visualMesh = data.ToMesh(visualMesh, name, false);
        colliderMesh = data.ToMesh(colliderMesh, name + " Collider", true);

        GetComponent<MeshFilter>().sharedMesh = visualMesh;
        MeshCollider meshCollider = GetComponent<MeshCollider>();
        meshCollider.sharedMesh = null; // yeniden pişirmeyi zorla
        meshCollider.sharedMesh = colliderMesh;
    }

    /// <summary>Şekli tanımlayan yüzeyleri data'ya ekler.</summary>
    protected abstract void Build(MeshData data);

    static void Release(Mesh mesh)
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
    }

    /// <summary>Üretilen yüzeyleri toplar ve Mesh'e çevirir.</summary>
    protected class MeshData
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<List<int>> submeshes = new List<List<int>>();
        readonly List<int> colliderTriangles = new List<int>();

        /// <summary>Tek bir nokta ekler, sırasını döndürür.</summary>
        public int AddVertex(Vector3 position, Vector2 uv)
        {
            vertices.Add(position);
            uvs.Add(uv);
            return vertices.Count - 1;
        }

        /// <summary>Tek bir üçgen ekler. Ön yüz, a→b→c yukarıdan bakınca saat yönünde dönen taraftır.</summary>
        public void AddTriangle(int submesh, bool collide, int a, int b, int c)
        {
            AddTriangle(Submesh(submesh), collide, a, b, c);
        }

        /// <summary>Kullanılmasa bile bu kadar malzeme yuvası olsun (Materials listesiyle eşleşsin).</summary>
        public void EnsureSubmeshes(int count) => Submesh(count - 1);

        List<int> Submesh(int index)
        {
            while (submeshes.Count <= index) submeshes.Add(new List<int>());
            return submeshes[index];
        }

        /// <summary>
        /// Satır x sütun nokta ızgarasını yüzey olarak ekler.
        /// Yüzeyin ön tarafı "satır yönü x sütun yönü" tarafıdır
        /// (ör. satırlar ileri, sütunlar sağa gidiyorsa yüzey yukarı bakar).
        /// submesh = kullanılacak malzemenin sırası. collide = false ise collider'a girmez.
        /// </summary>
        public void AddGrid(Vector3[,] points, int submesh, bool collide = true)
        {
            int rows = points.GetLength(0);
            int cols = points.GetLength(1);
            int start = vertices.Count;
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    AddVertex(points[r, c], Vector2.zero);

            List<int> triangles = Submesh(submesh);

            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    int a = start + r * cols + c;
                    int b = a + cols;   // sonraki satır
                    int d = a + 1;      // sonraki sütun
                    int e = b + 1;
                    AddTriangle(triangles, collide, a, b, d);
                    AddTriangle(triangles, collide, d, b, e);
                }
            }
        }

        void AddTriangle(List<int> triangles, bool collide, int a, int b, int c)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            if (!collide) return;
            colliderTriangles.Add(a); colliderTriangles.Add(b); colliderTriangles.Add(c);
        }

        public Mesh ToMesh(Mesh mesh, string meshName, bool forCollider)
        {
            if (mesh == null) mesh = new Mesh { hideFlags = HideFlags.DontSave };
            else mesh.Clear();

            mesh.name = meshName;
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            if (!forCollider) mesh.SetUVs(0, uvs);

            if (forCollider)
            {
                mesh.subMeshCount = 1;
                mesh.SetTriangles(colliderTriangles, 0);
            }
            else
            {
                mesh.subMeshCount = Mathf.Max(1, submeshes.Count);
                for (int i = 0; i < submeshes.Count; i++) mesh.SetTriangles(submeshes[i], i);
            }

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
