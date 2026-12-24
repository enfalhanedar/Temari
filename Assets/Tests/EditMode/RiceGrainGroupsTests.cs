using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// Pirinç tane gruplaması (RiceGrainGroups). Yalnız bellekte sentetik mesh kullanır; sahne ya da asset yazmaz.
    /// Grup sırası önemlidir: soya, nehir ve yumuşak gövde rastgele değerleri bu sırayla dağıtır.
    /// </summary>
    public class RiceGrainGroupsTests
    {
        Mesh mesh;

        [TearDown]
        public void TearDown()
        {
            if (mesh != null) Object.DestroyImmediate(mesh);
            mesh = null;
        }

        Mesh Make(Vector3[] verts, params int[][] submeshes)
        {
            mesh = new Mesh { vertices = verts, subMeshCount = submeshes.Length };
            for (int s = 0; s < submeshes.Length; s++) mesh.SetTriangles(submeshes[s], s, false);
            return mesh;
        }

        static readonly Vector3[] TwoQuads =
        {
            new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(0, 1, 0),
            new Vector3(3, 0, 0), new Vector3(4, 0, 0), new Vector3(4, 1, 0), new Vector3(3, 1, 0),
        };

        [Test]
        public void SingleSubmesh_SeparateMode_GroupsConnectedIslands()
        {
            Mesh m = Make(TwoQuads, new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 });
            int[] g = RiceGrainGroups.Build(m, TwoQuads, RiceGrainGroups.CoreMode.SeparateIfMultiSubmesh, out Vector3[] c);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 1, 1, 1, 1 }, g, "tek alt mesh'te çekirdek yoktur");
            Assert.AreEqual(2, c.Length);
            Assert.AreEqual(new Vector3(0.5f, 0.5f, 0f), c[0], "merkez köşe ortalamasıdır");
            Assert.AreEqual(new Vector3(3.5f, 0.5f, 0f), c[1]);
        }

        [Test]
        public void SingleSubmesh_ExcludeMode_EverythingIsCore()
        {
            Mesh m = Make(TwoQuads, new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 });
            int[] g = RiceGrainGroups.Build(m, TwoQuads, RiceGrainGroups.CoreMode.ExcludeSubmesh0, out Vector3[] c);
            CollectionAssert.AreEqual(new[] { -1, -1, -1, -1, -1, -1, -1, -1 }, g, "alt mesh 0 her zaman çekirdek");
            Assert.AreEqual(0, c.Length);
        }

        // Çekirdek dörtgen (alt mesh 0), dikişi ayrık iki üçgenden oluşan bir tane ve ayrı bir tane (alt mesh 1).
        static readonly Vector3[] CoreAndGrains =
        {
            new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(0, 1, 0),
            new Vector3(2, 0, 0), new Vector3(3, 0, 0), new Vector3(2.5f, 1, 0),
            new Vector3(3, 0, 0), new Vector3(2.5f, 1, 0), new Vector3(3.5f, 1, 0),
            new Vector3(5, 0, 0), new Vector3(6, 0, 0), new Vector3(5.5f, 1, 0),
        };
        static readonly int[] CoreTris = { 0, 1, 2, 0, 2, 3 };
        static readonly int[] GrainTris = { 4, 5, 6, 7, 9, 8, 10, 11, 12 };

        [Test]
        public void SeparateMode_EachCoreVertexIsItsOwnGroupInPlace_SeamWelded()
        {
            Mesh m = Make(CoreAndGrains, CoreTris, GrainTris);
            int[] g = RiceGrainGroups.Build(m, CoreAndGrains, RiceGrainGroups.CoreMode.SeparateIfMultiSubmesh, out Vector3[] c);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 4, 4, 4, 4, 4, 5, 5, 5 }, g,
                "çekirdek köşeler köşe sırasında tek başına grup; dikişte aynı konumdaki köşeler birleşir");
            Assert.AreEqual(6, c.Length);
            Assert.AreEqual(CoreAndGrains[2], c[2], "tek köşeli grubun merkezi köşenin kendisi");
        }

        [Test]
        public void ExcludeMode_CoreIsMinusOne_GrainsNumberedFromZero()
        {
            Mesh m = Make(CoreAndGrains, CoreTris, GrainTris);
            int[] g = RiceGrainGroups.Build(m, CoreAndGrains, RiceGrainGroups.CoreMode.ExcludeSubmesh0, out Vector3[] c);
            CollectionAssert.AreEqual(new[] { -1, -1, -1, -1, 0, 0, 0, 0, 0, 0, 1, 1, 1 }, g);
            Assert.AreEqual(2, c.Length);
            Assert.AreEqual(new Vector3(5.5f, 1f / 3f, 0f), c[1]);
        }

        [Test]
        public void GroupOrder_IsFirstSeenVertexOrder_NotTriangleOrder()
        {
            var v = new[]
            {
                new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0),
                new Vector3(5, 0, 0), new Vector3(6, 0, 0), new Vector3(5, 1, 0),
            };
            // Üçgen listesinde ikinci ada önce geliyor; grup numarası yine en küçük köşe indeksine göre verilir.
            Mesh m = Make(v, new int[0], new[] { 3, 4, 5, 0, 1, 2 });
            int[] g = RiceGrainGroups.Build(m, v, RiceGrainGroups.CoreMode.ExcludeSubmesh0, out _);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 1, 1, 1 }, g);
        }

        [Test]
        public void Weld_UsesTenthOfAMillimetreRounding()
        {
            var v = new[]
            {
                new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0),
                new Vector3(1.00004f, 0, 0), new Vector3(2, 0, 0), new Vector3(1, 1, 0),
                new Vector3(1.00006f, 0, 0), new Vector3(1, -1, 0), new Vector3(2, -1, 0),
            };
            Mesh m = Make(v, new int[0], new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8 });
            int[] g = RiceGrainGroups.Build(m, v, RiceGrainGroups.CoreMode.ExcludeSubmesh0, out Vector3[] c);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0, 1, 1, 1 }, g,
                "0,04 mm aynı köşeye yuvarlanıp birleşir, 0,06 mm ayrı kalır");
            Assert.AreEqual(2, c.Length);
        }

        [Test]
        public void UnreferencedVertex_IsOwnGroup_AndEmptySubmeshesAreSkipped()
        {
            var v = new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(9, 9, 9) };
            Mesh m = Make(v, new[] { 0, 1, 2 }, new int[0], new int[0]);
            int[] sep = RiceGrainGroups.Build(m, v, RiceGrainGroups.CoreMode.SeparateIfMultiSubmesh, out _);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, sep);
            int[] exc = RiceGrainGroups.Build(m, v, RiceGrainGroups.CoreMode.ExcludeSubmesh0, out Vector3[] c);
            CollectionAssert.AreEqual(new[] { -1, -1, -1, 0 }, exc, "üçgene bağlı olmayan köşe çekirdek sayılmaz");
            Assert.AreEqual(new Vector3(9, 9, 9), c[0]);
        }
    }
}
