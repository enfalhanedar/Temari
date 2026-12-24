using System;
using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>
    /// Challenge kişisel rekorları (ChallengeRecords). Gerçek rekor anahtarlarına dokunulmaz: her test benzersiz, sahte bir
    /// prefix kullanır ve oluşturduğu PlayerPrefs anahtarlarını sonunda siler.
    /// </summary>
    public class ChallengeRecordsTests
    {
        string prefix;

        [SetUp]
        public void Build() => prefix = "__TemariTest_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".best";

        [TearDown]
        public void Clean()
        {
            foreach (ChallengeDifficulty d in Enum.GetValues(typeof(ChallengeDifficulty)))
                PlayerPrefs.DeleteKey(ChallengeRecords.Key(d, prefix));
            PlayerPrefs.Save();
        }

        [Test]
        public void NoRecordAtFirst()
        {
            Assert.IsFalse(ChallengeRecords.TryGetBest(ChallengeDifficulty.Normal, out int best, prefix));
            Assert.AreEqual(0, best);
        }

        [Test]
        public void FirstClearIsNewRecord()
        {
            Assert.IsTrue(ChallengeRecords.SubmitCleared(ChallengeDifficulty.Normal, 340, out _, prefix));
            Assert.IsTrue(ChallengeRecords.TryGetBest(ChallengeDifficulty.Normal, out int best, prefix));
            Assert.AreEqual(340, best);
        }

        [Test]
        public void OnlyHigherScoreReplaces()
        {
            ChallengeRecords.SubmitCleared(ChallengeDifficulty.Hard, 600, out _, prefix);
            Assert.IsFalse(ChallengeRecords.SubmitCleared(ChallengeDifficulty.Hard, 600, out int prev, prefix), "eşit skor rekor değil");
            Assert.AreEqual(600, prev);
            Assert.IsFalse(ChallengeRecords.SubmitCleared(ChallengeDifficulty.Hard, 550, out _, prefix));
            Assert.IsTrue(ChallengeRecords.SubmitCleared(ChallengeDifficulty.Hard, 610, out prev, prefix));
            Assert.AreEqual(600, prev);
            ChallengeRecords.TryGetBest(ChallengeDifficulty.Hard, out int best, prefix);
            Assert.AreEqual(610, best);
        }

        [Test]
        public void DifficultiesAreSeparate()
        {
            ChallengeRecords.SubmitCleared(ChallengeDifficulty.Easy, 900, out _, prefix);
            Assert.IsFalse(ChallengeRecords.TryGetBest(ChallengeDifficulty.Impossible, out _, prefix));
            Assert.IsTrue(ChallengeRecords.SubmitCleared(ChallengeDifficulty.Impossible, 100, out _, prefix));
            ChallengeRecords.TryGetBest(ChallengeDifficulty.Easy, out int easy, prefix);
            Assert.AreEqual(900, easy);
        }

        [Test]
        public void KeyIsVersionedAndPerDifficulty()
        {
            Assert.AreEqual("temari.challenge.best.v1.Normal", ChallengeRecords.Key(ChallengeDifficulty.Normal));
            Assert.AreNotEqual(ChallengeRecords.Key(ChallengeDifficulty.Easy, prefix), ChallengeRecords.Key(ChallengeDifficulty.Hard, prefix));
        }
    }
}
