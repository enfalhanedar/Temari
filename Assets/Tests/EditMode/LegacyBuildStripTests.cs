using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>P9: LegacyBuildStrip.Check yalnız tek, kapalı, beklenen boyuttaki ve referanssız kökleri çıkarır.</summary>
    public class LegacyBuildStripTests : TempSceneFixture
    {
        LegacyBuildStripSettings settings;
        GameObject legacy;

        [SetUp]
        public void Build()
        {
            legacy = Node("OldMap");
            Node("A", legacy.transform);
            Node("B", Node("C", legacy.transform).transform);     // toplam 4 obje
            legacy.SetActive(false);
            Node("Kitchen");
            settings = ScriptableObject.CreateInstance<LegacyBuildStripSettings>();
            settings.scenePath = TestScene.path;
            settings.roots.Add(new LegacyBuildStripSettings.StripRoot { name = "OldMap", expectedObjectCount = 4 });
        }

        [TearDown]
        public void Clean() => Object.DestroyImmediate(settings);

        [Test]
        public void InactiveRootWithExpectedCount_IsStripped()
        {
            List<GameObject> roots = LegacyBuildStrip.Check(TestScene, settings, out string problems, out int objects);
            Assert.IsNotNull(roots, problems);
            CollectionAssert.AreEqual(new[] { legacy }, roots);
            Assert.AreEqual(4, objects);
        }

        [Test]
        public void ActiveRoot_IsNotStripped()
        {
            legacy.SetActive(true);
            Assert.IsNull(LegacyBuildStrip.Check(TestScene, settings, out string problems, out _));
            StringAssert.Contains("açık", problems);
        }

        [Test]
        public void ObjectCountMismatch_StripsNothing()
        {
            Node("New", legacy.transform);
            Assert.IsNull(LegacyBuildStrip.Check(TestScene, settings, out string problems, out _));
            StringAssert.Contains("beklenen 4", problems);
        }

        [Test]
        public void MissingOrDuplicateRoot_StripsNothing([Values(0, 2)] int copies)
        {
            if (copies == 0) legacy.name = "Renamed";
            else Node("OldMap").SetActive(false);
            Assert.IsNull(LegacyBuildStrip.Check(TestScene, settings, out string problems, out _));
            StringAssert.Contains(copies + " adet", problems);
        }

        [Test]
        public void ReferenceFromRemainingObject_StripsNothing()
        {
            Node("Logic").AddComponent<TestReferenceHolder>().target = legacy.transform.GetChild(0).gameObject;
            Assert.IsNull(LegacyBuildStrip.Check(TestScene, settings, out string problems, out _));
            StringAssert.Contains("referans", problems);
        }

        [Test]
        public void ReferenceInsideStrippedRoot_IsAllowed()
        {
            GameObject inside = legacy.transform.GetChild(0).gameObject;
            inside.AddComponent<TestReferenceHolder>().target = legacy;
            Assert.IsNotNull(LegacyBuildStrip.Check(TestScene, settings, out string problems, out _), problems);
        }
    }
}
