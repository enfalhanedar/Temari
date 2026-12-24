using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// TemariSoftBody kancaları (Challenge topping'leri): görsel yarıçap pirinçten alınır (malzeme parçası daha çok köşeli
    /// olsa bile) ve SetExcluded/Rebind kurulumdan önce hiçbir şey yapmaz. Yalnız bellekte mesh kullanır; Test Runner'ın
    /// kaydedilmemiş sahnesinde obje oluşturup siler.
    /// </summary>
    public class SoftBodyHookTests : TempSceneFixture
    {
        readonly List<Object> meshes = new List<Object>();

        [TearDown]
        public void DestroyMeshes()
        {
            foreach (Object o in meshes) if (o != null) Object.DestroyImmediate(o);
            meshes.Clear();
        }

        // Yarıçapı r olan n köşeli nokta bulutu (üçgenler sıralı köşelerden).
        Mesh Cloud(int n, float r)
        {
            var v = new Vector3[n - n % 3];
            for (int i = 0; i < v.Length; i++)
            {
                float a = i * 2.3999632f, y = 1f - 2f * (i + 0.5f) / v.Length, s = Mathf.Sqrt(1f - y * y);
                v[i] = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s) * r;
            }
            var t = new int[v.Length];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            var m = new Mesh { vertices = v };
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            meshes.Add(m);
            return m;
        }

        MeshFilter Part(string name, Transform parent, Mesh mesh)
        {
            GameObject go = Node(name, parent);
            var f = go.AddComponent<MeshFilter>();
            f.sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return f;
        }

        static void Initialize(TemariSoftBody sb) =>
            typeof(TemariSoftBody).GetMethod("Initialize", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(sb, null);

        TemariSoftBody Ball(out MeshFilter rice, out MeshFilter topping, int toppingVerts, float toppingRadius)
        {
            GameObject ball = Node("SoftBodyHookTests_Ball");
            ball.SetActive(false);   // bileşen eklenirken Unity mesajı çalışmasın
            var sb = ball.AddComponent<TemariSoftBody>();
            Transform anchor = Node("ToppingAnchor", ball.transform).transform;
            rice = Part("Rice", anchor, Cloud(300, 0.5f));
            GameObject partRoot = Node("Topping", anchor);
            partRoot.AddComponent<ToppingPart>();
            topping = Part("ToppingMesh", partRoot.transform, Cloud(toppingVerts, toppingRadius));
            return sb;
        }

        [Test]
        public void VisualRadius_ComesFromRice_WhenToppingHasMoreVertices()
        {
            TemariSoftBody sb = Ball(out _, out _, 900, 0.7f);
            Initialize(sb);
            Assert.AreEqual(0.5f, sb.VisualRadius, 1e-4f, "çok köşeli malzeme parçası yarıçapı belirlemez");
        }

        [Test]
        public void VisualRadius_RiceStillBiggest_SameAsBefore()
        {
            TemariSoftBody sb = Ball(out _, out _, 60, 0.7f);
            Initialize(sb);
            Assert.AreEqual(0.5f, sb.VisualRadius, 1e-4f);
        }

        [Test]
        public void Hooks_BeforeInitialize_DoNothing()
        {
            TemariSoftBody sb = Ball(out MeshFilter rice, out MeshFilter topping, 60, 0.6f);
            Mesh original = topping.sharedMesh;
            Assert.IsFalse(sb.IsInitialized);
            Assert.IsFalse(sb.SetExcluded(topping, true));
            Assert.IsFalse(sb.Rebind(topping, original));
            Assert.IsFalse(sb.LatticeReady);
            Assert.AreSame(original, topping.sharedMesh);
        }

        [Test]
        public void SetExcluded_AfterInitialize_FindsPart()
        {
            TemariSoftBody sb = Ball(out MeshFilter rice, out MeshFilter topping, 60, 0.6f);
            Initialize(sb);
            Assert.IsTrue(sb.SetExcluded(topping, true));
            Assert.IsTrue(sb.SetExcluded(topping, false));
            Assert.IsFalse(sb.SetExcluded(null, true));
            Assert.IsFalse(sb.LatticeReady, "kafes yalnız riceLattice ile ve ilk adımda kurulur");
            var ws = new float[TemariSoftBody.LatticeSkinK];
            var ids = new int[TemariSoftBody.LatticeSkinK];
            Assert.IsFalse(sb.BindLatticePoint(Vector3.up, ids, ws, 0));
            Assert.AreEqual(Vector3.zero, sb.LatticeDisplacement(ids, ws, 0));
        }

        [Test]
        public void Register_AddsLatePart_UnregisterRestoresOriginal()
        {
            TemariSoftBody sb = Ball(out MeshFilter rice, out _, 60, 0.6f);
            Initialize(sb);
            GameObject late = Node("LateTopping", rice.transform.parent);
            late.AddComponent<ToppingPart>();
            MeshFilter f = Part("LateMesh", late.transform, Cloud(90, 0.55f));
            Mesh original = f.sharedMesh;
            var rest = new List<Vector3>();
            Assert.IsFalse(sb.TryGetRestVertices(f, rest), "kayıtlı değilken dinlenme köşesi yok");
            Assert.IsTrue(sb.Register(f));
            Assert.AreSame(original, f.sharedMesh, "bileşen kapalıyken (test topu inaktif) orijinal mesh kalır");
            Assert.IsTrue(sb.TryGetRestVertices(f, rest));
            Assert.AreEqual(original.vertexCount, rest.Count);
            Assert.AreEqual(0.5f, sb.VisualRadius, 1e-4f, "geç kayıt görsel yarıçapı değiştirmez");
            Assert.IsTrue(sb.Register(f), "ikinci kayıt Rebind gibi davranır");
            Assert.IsTrue(sb.Unregister(f));
            Assert.AreSame(original, f.sharedMesh);
            Assert.IsFalse(sb.Unregister(f));
        }

        [Test]
        public void Unregister_RefusesRiceAndSetupParts()
        {
            TemariSoftBody sb = Ball(out MeshFilter rice, out MeshFilter topping, 60, 0.6f);
            Assert.IsFalse(sb.Register(topping), "kurulumdan önce false");
            Initialize(sb);
            Assert.IsFalse(sb.Unregister(rice));
            Assert.IsFalse(sb.Unregister(topping));
            Assert.IsFalse(sb.Register(null));
        }
    }
}
