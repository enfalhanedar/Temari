using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// Pirinç kaplaması (RiceCoatingLayer; soya ve nehir ortak kullanır). Yalnız bellekte sentetik mesh ve materyal
    /// kullanır; Test Runner'ın kaydedilmemiş sahnesinde obje oluşturup siler, sahne ya da asset yazmaz.
    /// Beklenen değerler bileşenlerin kullandığı ifadelerle aynı sırada hesaplanır (bit düzeyinde eşitlik).
    /// </summary>
    public class RiceCoatingLayerTests
    {
        readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--) if (created[i] != null) Object.DestroyImmediate(created[i]);
            created.Clear();
        }

        T Track<T>(T o) where T : Object { created.Add(o); return o; }

        // Üç ayrı üçgen = üç tane (tek alt mesh).
        static readonly Vector3[] ThreeGrains =
        {
            new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0.5f, 1, 0),
            new Vector3(3, 0, 0), new Vector3(4, 0, 0), new Vector3(3.5f, 1, 0),
            new Vector3(6, 0, 0), new Vector3(7, 0, 0), new Vector3(6.5f, 1, 0),
        };

        MeshFilter MakeRice(Transform parent = null, Vector3[] verts = null)
        {
            var go = Track(new GameObject("RiceCoatingLayerTests_Rice"));
            if (parent != null) go.transform.SetParent(parent, false);
            var mesh = Track(new Mesh { vertices = verts ?? ThreeGrains });
            var tris = new int[mesh.vertexCount];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetTriangles(tris, 0);
            var f = go.AddComponent<MeshFilter>();
            f.sharedMesh = mesh;
            go.AddComponent<MeshRenderer>();
            return f;
        }

        RiceCoatingLayer MakeLayer(int seed = 4711)
        {
            MeshFilter f = MakeRice();
            Mesh original = f.sharedMesh;
            var layer = new RiceCoatingLayer(f, null, seed);
            Track(layer.mesh);
            Assert.AreNotSame(original, layer.mesh, "yumuşak gövde yoksa mesh kopyalanır");
            return layer;
        }

        static float ExpectedDip(float s, float a, float dip, float perSecond, bool fresh)
        {
            if (fresh) s += (1f - s) * dip * a;
            s += (1f - s) * perSecond * a;
            return Mathf.Min(1f, s);
        }

        [Test]
        public void Setup_CopiesMeshAndInitialisesColors()
        {
            MeshFilter f = MakeRice();
            Mesh original = f.sharedMesh;
            var layer = new RiceCoatingLayer(f, null, 4711);
            Track(layer.mesh);

            Assert.AreSame(layer.mesh, f.sharedMesh, "kopya filtreye atanır");
            Assert.AreEqual(0, original.colors32.Length, "kaynak mesh'e renk yazılmaz");
            Assert.AreEqual(3, layer.groupCenter.Length);
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 1, 1, 1, 2, 2, 2 }, layer.vertexGroup);
            Color32[] c = layer.mesh.colors32;
            for (int i = 0; i < c.Length; i++)
            {
                int g = layer.vertexGroup[i];
                Assert.AreEqual(new Color32(255, 255, layer.noise[g], 255), c[i]);
            }
            for (int g = 0; g < 3; g++)
            {
                Assert.That(layer.absorb[g], Is.InRange(0.6f, 1.1f));
                Assert.That(layer.delay[g], Is.InRange(0f, 1f));
                Assert.AreEqual(0f, layer.stain[g]);
                Assert.AreEqual(0f, layer.wet[g]);
                Assert.IsFalse(layer.submerged[g]);
            }
            Assert.IsFalse(layer.dirty);
            Assert.AreEqual(0f, layer.Coverage);
        }

        [Test]
        public void Setup_ReachIsSixtyPercentOfFarthestVertex()
        {
            var layer = MakeLayer();
            Vector3 c0 = (ThreeGrains[0] + ThreeGrains[1] + ThreeGrains[2]) / 3f;
            float far = 0f;
            for (int i = 0; i < 3; i++) far = Mathf.Max(far, (ThreeGrains[i] - c0).magnitude);
            Assert.AreEqual(far * 0.6f, layer.groupReach[0]);
        }

        [Test]
        public void Setup_SameSeedIsDeterministic_DifferentSeedDiffers()
        {
            var a = MakeLayer(4711);
            var b = MakeLayer(4711);
            var c = MakeLayer(1704);
            CollectionAssert.AreEqual(a.absorb, b.absorb);
            CollectionAssert.AreEqual(a.delay, b.delay);
            CollectionAssert.AreEqual(a.noise, b.noise);
            CollectionAssert.AreNotEqual(a.absorb, c.absorb);
        }

        [Test]
        public void Dip_FirstEntryAddsDipThenPerSecond()
        {
            var layer = MakeLayer();
            float a = layer.absorb[0];
            layer.Dip(0, true, 0.3f, 0.02f);
            Assert.AreEqual(ExpectedDip(0f, a, 0.3f, 0.02f, true), layer.stain[0]);
            Assert.AreEqual(layer.stain[0], layer.peak[0]);
            Assert.AreEqual(1f, layer.wet[0]);
            Assert.AreEqual(0f, layer.dryTime[0]);
            Assert.IsTrue(layer.submerged[0]);
            Assert.IsTrue(layer.anySubmerged);
            Assert.IsTrue(layer.dirty);
            Assert.AreEqual(0f, layer.stain[1], "diğer taneler değişmez");
        }

        [Test]
        public void Dip_StayingAddsOnlyPerSecond()
        {
            var layer = MakeLayer();
            float a = layer.absorb[0];
            layer.Dip(0, true, 0.3f, 0.02f);
            float s = layer.stain[0];
            layer.Dip(0, true, 0.3f, 0.02f);
            Assert.AreEqual(ExpectedDip(s, a, 0.3f, 0.02f, false), layer.stain[0]);
        }

        [Test]
        public void Dip_StainIsCappedAtOne()
        {
            var layer = MakeLayer();
            for (int i = 0; i < 5; i++) layer.Dip(0, true, 5f, 5f);
            Assert.AreEqual(1f, layer.stain[0]);
        }

        [Test]
        public void Dip_OutsideOnlyClearsSubmergedFlag()
        {
            var layer = MakeLayer();
            layer.Dip(0, true, 0.3f, 0.02f);
            float s = layer.stain[0];
            layer.dirty = false;
            layer.Dip(0, false, 0.3f, 0.02f);
            Assert.AreEqual(s, layer.stain[0]);
            Assert.IsFalse(layer.submerged[0]);
            Assert.IsFalse(layer.dirty);
            Assert.IsTrue(layer.anySubmerged, "anySubmerged yalnız ClearSubmerged ile temizlenir");
            layer.ClearSubmerged();
            Assert.IsFalse(layer.anySubmerged);
        }

        [Test]
        public void ClearSubmerged_ReleasesAllGrains()
        {
            var layer = MakeLayer();
            layer.Dip(0, true, 0.3f, 0.02f);
            layer.Dip(1, true, 0.3f, 0.02f);
            layer.ClearSubmerged();
            CollectionAssert.AreEqual(new[] { false, false, false }, layer.submerged);
            Assert.IsFalse(layer.anySubmerged);
        }

        [Test]
        public void Dry_SubmergedGrainDoesNotDry()
        {
            var layer = MakeLayer();
            layer.Dip(0, true, 0.3f, 0.02f);
            float s = layer.stain[0];
            layer.Dry(1f, 2f, 0.3f, 0.5f);
            Assert.AreEqual(s, layer.stain[0]);
            Assert.AreEqual(1f, layer.wet[0]);
            Assert.AreEqual(0f, layer.dryTime[0]);
        }

        [Test]
        public void Dry_WetFadesBeforeStain_AndAllZeroAfterTotal()
        {
            var layer = MakeLayer();
            for (int g = 0; g < 3; g++) layer.Dip(g, true, 0.5f, 0f);
            layer.ClearSubmerged();
            const float total = 2f, variation = 0.3f, wetFraction = 0.5f, dt = 0.05f;
            bool sawWetGoneStainLeft = false;
            for (float t = 0f; t < total + 0.5f * dt; t += dt)
            {
                layer.Dry(dt, total, variation, wetFraction);
                for (int g = 0; g < 3; g++)
                {
                    Assert.That(layer.stain[g], Is.LessThanOrEqualTo(layer.peak[g]));
                    if (layer.wet[g] == 0f && layer.stain[g] > 0f) sawWetGoneStainLeft = true;
                }
            }
            Assert.IsTrue(sawWetGoneStainLeft, "ıslaklık boyadan önce biter");
            for (int g = 0; g < 3; g++)
            {
                Assert.AreEqual(0f, layer.stain[g], "toplam süre sonunda boya tam sıfır");
                Assert.AreEqual(0f, layer.wet[g]);
                Assert.AreEqual(0f, layer.peak[g]);
            }
            layer.dirty = false;
            layer.Dry(dt, total, variation, wetFraction);
            Assert.IsFalse(layer.dirty, "kuru tanede değişiklik yoksa dirty kalkmaz");
        }

        [Test]
        public void Dry_MatchesFadeFormula()
        {
            var layer = MakeLayer();
            layer.Dip(0, true, 0.5f, 0f);
            layer.ClearSubmerged();
            float peak = layer.peak[0], delay = layer.delay[0];
            const float total = 2f, variation = 0.3f, wetFraction = 0.5f, dt = 0.9f;
            layer.Dry(dt, total, variation, wetFraction);
            float span = total * (1f - variation);
            float p = Mathf.Clamp01((dt - delay * variation * total) / span);
            float q = Mathf.Clamp01(p / wetFraction);
            Assert.AreEqual(1f - q * q * (3f - 2f * q), layer.wet[0]);
            Assert.AreEqual(peak * (1f - p * p * (3f - 2f * p)), layer.stain[0]);
            Assert.AreEqual(dt, layer.dryTime[0]);
        }

        [Test]
        public void Dip_RediveMidFadeRestartsFadeAndKeepsStain()
        {
            var layer = MakeLayer();
            float a = layer.absorb[0];
            layer.Dip(0, true, 0.5f, 0f);
            layer.ClearSubmerged();
            layer.Dry(1.2f, 2f, 0.3f, 0.5f);
            float faded = layer.stain[0];
            Assert.That(faded, Is.GreaterThan(0f).And.LessThan(layer.peak[0]));
            layer.Dip(0, true, 0.5f, 0f);
            Assert.AreEqual(ExpectedDip(faded, a, 0.5f, 0f, true), layer.stain[0], "birikmiş boya korunur");
            Assert.AreEqual(layer.stain[0], layer.peak[0]);
            Assert.AreEqual(0f, layer.dryTime[0], "solma baştan başlar");
            Assert.AreEqual(1f, layer.wet[0]);
        }

        [Test]
        public void WriteColors_SetsCoverageAndVertexColors()
        {
            var layer = MakeLayer();
            layer.stain[0] = 0.5f; layer.wet[0] = 0.25f;
            layer.stain[2] = 1f; layer.wet[2] = 1f;
            layer.dirty = true;
            layer.WriteColors();
            Assert.IsFalse(layer.dirty);
            float sum = 0f;
            for (int g = 0; g < 3; g++) sum += layer.stain[g];
            Assert.AreEqual(sum / 3f, layer.Coverage, "Coverage tane ortalamasıdır");
            Color32[] c = layer.mesh.colors32;
            for (int i = 0; i < c.Length; i++)
            {
                int g = layer.vertexGroup[i];
                Assert.AreEqual((byte)(255f - layer.stain[g] * 255f), c[i].r);
                Assert.AreEqual((byte)(255f - layer.wet[g] * 255f), c[i].g);
                Assert.AreEqual(layer.noise[g], c[i].b);
                Assert.AreEqual(255, c[i].a);
            }
        }

        [Test]
        public void CloneMaterials_CopiesBaseValuesAndKeepsNullSlots()
        {
            MeshFilter f = MakeRice();
            Shader standard = Shader.Find("Standard");
            var src = Track(new Material(standard) { name = "RiceSrc" });
            src.SetColor("_Color", new Color(0.9f, 0.8f, 0.7f, 1f));
            src.SetFloat("_Glossiness", 0.42f);
            src.SetFloat("_Metallic", 0.13f);
            var r = f.GetComponent<MeshRenderer>();
            r.sharedMaterials = new[] { src, null };
            var layer = new RiceCoatingLayer(f, null, 4711);
            Track(layer.mesh);

            Material[] mats = layer.CloneMaterials(standard, " (Test)");
            foreach (var m in mats) if (m != null) Track(m);
            Assert.AreEqual(2, mats.Length);
            Assert.IsNull(mats[1], "boş yuva boş kalır");
            Assert.AreNotSame(src, mats[0]);
            Assert.AreEqual("RiceSrc (Test)", mats[0].name);
            Assert.AreEqual(src.GetColor("_Color"), mats[0].GetColor("_Color"));
            Assert.AreEqual(src.GetFloat("_Glossiness"), mats[0].GetFloat("_Glossiness"));
            // _Metallic Standard shader'da [Gamma]: her Get/Set renk uzayı dönüşümünden geçer (eski kodda da aynı), bu yüzden tolerans.
            Assert.AreEqual(src.GetFloat("_Metallic"), mats[0].GetFloat("_Metallic"), 1e-5f);
            CollectionAssert.AreEqual(mats, r.sharedMaterials, "kopyalar renderer'a atanır");
            Assert.AreEqual("RiceSrc", src.name, "kaynak materyal değişmez");
        }

        [Test]
        public void FindRice_PicksLargestMeshOutsideToppingParts()
        {
            var root = Track(new GameObject("RiceCoatingLayerTests_Anchor")).transform;
            var small = MakeRice(root, new[] { Vector3.zero, Vector3.right, Vector3.up });
            var big = MakeRice(root);
            var toppingGo = Track(new GameObject("RiceCoatingLayerTests_Topping"));
            toppingGo.transform.SetParent(root, false);
            toppingGo.AddComponent<ToppingPart>();
            var bigger = new Vector3[30];
            for (int i = 0; i < bigger.Length; i++) bigger[i] = new Vector3(i, i % 3, 0);
            MakeRice(toppingGo.transform, bigger);

            Assert.AreSame(big, RiceCoatingLayer.FindRice(root), "malzeme parçası sayılmaz");
            Assert.AreNotSame(small, RiceCoatingLayer.FindRice(root));
            Assert.IsNull(RiceCoatingLayer.FindRice(Track(new GameObject("RiceCoatingLayerTests_Empty")).transform));
        }
    }
}
