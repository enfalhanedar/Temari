using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// Adventure bölüm kilidi (AdventureMap.IsUnlocked + AdventureProgress). Gerçek ilerleme kayıtlarına dokunulmaz:
    /// testler her çalıştırmada benzersiz, sahte sahne adları kullanır ve oluşturdukları PlayerPrefs anahtarlarını sonunda siler.
    /// </summary>
    public class AdventureUnlockTests
    {
        const string KeyPrefix = "temari.adventure.cleared.";   // AdventureProgress ile aynı
        AdventureMap map;
        string a, b, c;
        int changes;

        [SetUp]
        public void Build()
        {
            string run = "__TemariTest_" + Guid.NewGuid().ToString("N").Substring(0, 8) + "_";
            a = run + "A"; b = run + "B"; c = run + "C";
            map = ScriptableObject.CreateInstance<AdventureMap>();
            map.chapters = new List<AdventureChapter>
            {
                new AdventureChapter { scene = a, title = "First" },
                new AdventureChapter { scene = b, title = "Second" },
                new AdventureChapter { scene = c, title = "Third", requires = a },   // ikinciyi atlayıp birinciye bağlı
            };
            changes = 0;
            AdventureProgress.Changed += OnChanged;
        }

        [TearDown]
        public void Clean()
        {
            AdventureProgress.Changed -= OnChanged;
            foreach (string s in new[] { a, b, c }) PlayerPrefs.DeleteKey(KeyPrefix + s);
            PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(map);
        }

        void OnChanged() => changes++;

        [Test]
        public void FirstChapter_IsAlwaysUnlocked()
        {
            Assert.IsTrue(map.IsUnlocked(0));
            Assert.IsFalse(map.IsUnlocked(-1));
        }

        [Test]
        public void NextChapter_UnlocksWhenPreviousIsCleared()
        {
            Assert.IsFalse(map.IsUnlocked(1));
            AdventureProgress.MarkCleared(a);
            Assert.IsTrue(map.IsUnlocked(1));
        }

        [Test]
        public void ClearingLaterChapter_DoesNotUnlockEarlierRequirement()
        {
            AdventureProgress.MarkCleared(b);
            Assert.IsFalse(map.IsUnlocked(2), "üçüncü bölüm birinciye bağlı");
            Assert.IsFalse(map.IsUnlocked(1), "ikinci bölüm birinci bitmeden açılmaz");
        }

        [Test]
        public void Requires_OverridesPreviousChapter()
        {
            AdventureProgress.MarkCleared(a);
            Assert.IsTrue(map.IsUnlocked(2));
            Assert.AreEqual("First", map.RequirementTitle(2));
            Assert.AreEqual("First", map.RequirementTitle(1));
            Assert.IsNull(map.RequirementTitle(0));
        }

        [Test]
        public void MarkCleared_IsPersistentAndRaisesChangedOnce()
        {
            AdventureProgress.MarkCleared(a);
            AdventureProgress.MarkCleared(a);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(1, PlayerPrefs.GetInt(KeyPrefix + a, 0));
            Assert.IsTrue(AdventureProgress.IsCleared(a));
        }

        [Test]
        public void EmptySceneName_IsIgnored()
        {
            AdventureProgress.MarkCleared("");
            AdventureProgress.MarkCleared(null);
            Assert.AreEqual(0, changes);
            Assert.IsFalse(AdventureProgress.IsCleared(""));
            Assert.IsFalse(AdventureProgress.IsCleared(null));
        }

        [Test]
        public void ProjectMap_Level02RequiresLevel01()
        {
            // Gerçek harita yalnız okunur; ilerleme sorgulanmaz.
            var real = AssetDatabase.LoadAssetAtPath<AdventureMap>("Assets/Data/AdventureMap.asset");
            Assert.IsNotNull(real, "Assets/Data/AdventureMap.asset bulunamadı");
            int l1 = real.IndexOf("Level01_Kitchen"), l2 = real.IndexOf("Level02_MomentumArena");
            Assert.AreEqual(0, l1, "ilk bölüm Level01 olmalı");
            Assert.AreEqual(1, l2, "ikinci bölüm Level02 olmalı");
            string req = real.chapters[l2].requires;
            Assert.AreEqual("Level01_Kitchen", string.IsNullOrEmpty(req) ? real.chapters[l2 - 1].scene : req);
        }
    }
}
