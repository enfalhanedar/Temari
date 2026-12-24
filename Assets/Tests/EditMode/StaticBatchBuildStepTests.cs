using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>P2: StaticBatchBuildStep.Collect yalnız birebir doğrulanan, güvenli renderer'ları seçer; aksi halde hiçbir şey.</summary>
    public class StaticBatchBuildStepTests : TempSceneFixture
    {
        StaticBatchBuildSettings settings;
        Transform map;

        [SetUp]
        public void Build()
        {
            settings = ScriptableObject.CreateInstance<StaticBatchBuildSettings>();
            map = Node("Map").transform;
            for (int i = 0; i < 4; i++) Cube("Block_" + i, map);
        }

        [TearDown]
        public void Clean() => Object.DestroyImmediate(settings);

        StaticBatchBuildSettings.SceneRoot Entry(int expected) =>
            new StaticBatchBuildSettings.SceneRoot { scenePath = TestScene.path, rootName = "Map", expectedRendererCount = expected };

        List<GameObject> Collect(int expected, out string problems) =>
            StaticBatchBuildStep.Collect(TestScene, Entry(expected), settings, out problems);

        [Test]
        public void ExactCount_ReturnsAllStaticRenderers()
        {
            List<GameObject> result = Collect(4, out string problems);
            Assert.IsNotNull(result, problems);
            Assert.AreEqual(4, result.Count);
            Assert.IsEmpty(problems);
        }

        [Test]
        public void CountMismatch_ReturnsNull([Values(3, 5)] int expected)
        {
            Assert.IsNull(Collect(expected, out string problems));
            StringAssert.Contains("beklenen " + expected, problems);
        }

        [Test]
        public void MissingExpectedCount_ReturnsNull()
        {
            Assert.IsNull(Collect(0, out string problems));
            StringAssert.Contains("ayarlanmamış", problems);
        }

        [Test]
        public void MissingRoot_ReturnsNull()
        {
            map.name = "Other";
            Assert.IsNull(Collect(4, out _));
        }

        [Test]
        public void DuplicateRoot_ReturnsNull()
        {
            Node("Map");
            Assert.IsNull(Collect(4, out string problems));
            StringAssert.Contains("2 adet", problems);
        }

        [Test]
        public void InactiveRoot_ReturnsNull()
        {
            map.gameObject.SetActive(false);
            Assert.IsNull(Collect(4, out _));
        }

        [Test]
        public void Rigidbody_ExcludesObjectAndChildren()
        {
            Transform moving = map.GetChild(0);
            Cube("Child", moving);
            moving.gameObject.AddComponent<Rigidbody>();
            AssertCandidates(3, moving.gameObject);
        }

        [Test]
        public void ReferencedByProjectComponent_IsExcluded()
        {
            GameObject referenced = map.GetChild(1).gameObject;
            Node("Logic").AddComponent<TestReferenceHolder>().target = referenced;
            AssertCandidates(3, referenced);
        }

        [Test]
        public void ProjectComponentOnRenderer_IsExcluded()
        {
            GameObject withScript = map.GetChild(2).gameObject;
            withScript.AddComponent<TestReferenceHolder>();
            AssertCandidates(3, withScript);
        }

        [Test]
        public void PassiveComponent_DoesNotExclude()
        {
            settings.passiveComponents.Add(nameof(TestReferenceHolder));
            map.GetChild(2).gameObject.AddComponent<TestReferenceHolder>();
            AssertCandidates(4, null);
        }

        [Test]
        public void TransparentMaterial_IsExcluded()
        {
            MeshRenderer mr = map.GetChild(3).GetComponent<MeshRenderer>();
            var transparent = new Material(mr.sharedMaterial) { renderQueue = 3000 };
            try
            {
                mr.sharedMaterial = transparent;
                AssertCandidates(3, mr.gameObject);
            }
            finally { Object.DestroyImmediate(transparent); }
        }

        [Test]
        public void ExcludedName_IsExcluded()
        {
            settings.excludedObjectNames.Add("Block_0");
            AssertCandidates(3, map.GetChild(0).gameObject);
        }

        [Test]
        public void DisabledRenderer_IsNotCandidate()
        {
            map.GetChild(0).GetComponent<MeshRenderer>().enabled = false;
            AssertCandidates(3, map.GetChild(0).gameObject);
        }

        /// <summary>Beklenen sayı tutunca liste döner ve dışlanan obje listede olmaz; bir eksik/fazla sayıda null döner.</summary>
        void AssertCandidates(int count, GameObject excluded)
        {
            List<GameObject> result = Collect(count, out string problems);
            Assert.IsNotNull(result, problems);
            Assert.AreEqual(count, result.Count);
            if (excluded != null) CollectionAssert.DoesNotContain(result, excluded);
            Assert.IsNull(Collect(count + 1, out _), "eski sayıyla birleştirme yapılmamalı");
        }
    }
}
