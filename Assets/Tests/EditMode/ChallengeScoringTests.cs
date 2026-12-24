using NUnit.Framework;

namespace Temari.Tests
{
    /// <summary>
    /// Challenge skoru (ChallengeScoring). Beklenen değerler elle hesaplanmıştır; formül değişirse testler bilerek bozulur.
    /// Zorluk değerleri geçici olduğu için testler asset'teki denge değerlerine değil, hesabın kendisine bakar.
    /// </summary>
    public class ChallengeScoringTests
    {
        [Test]
        public void Collectible_BaseScoreTimesMultipliers()
        {
            Assert.AreEqual(10, ChallengeScoring.Collectible(10, 0, true, 1f, 1f, out bool bonus));
            Assert.IsFalse(bonus, "bonusu olmayan türde bonus verilmez");
            Assert.AreEqual(15, ChallengeScoring.Collectible(10, 0, false, 1.5f, 1f, out _));
            Assert.AreEqual(30, ChallengeScoring.Collectible(10, 0, false, 1.5f, 2f, out _), "efekt çarpanı da uygulanır");
        }

        [Test]
        public void Collectible_FirstFindBonusOnlyOnFirstOfType()
        {
            Assert.AreEqual(12 + 30, ChallengeScoring.Collectible(10, 25, true, 1.2f, 1f, out bool first));
            Assert.IsTrue(first);
            Assert.AreEqual(12, ChallengeScoring.Collectible(10, 25, false, 1.2f, 1f, out bool again));
            Assert.IsFalse(again);
        }

        [Test]
        public void Collectible_BaseAndBonusAreRoundedSeparately()
        {
            // 5 × 1,5 = 7,5 → 8 ve 5 × 1,5 = 7,5 → 8: toplam 16 (tek yuvarlamada 15 olurdu).
            Assert.AreEqual(16, ChallengeScoring.Collectible(5, 5, true, 1.5f, 1f, out _));
        }

        [Test]
        public void Rounding_HalfToEven()
        {
            // Mathf.RoundToInt yarımları çifte yuvarlar; skor bu davranışa bağlı.
            Assert.AreEqual(2, ChallengeScoring.Collectible(5, 0, false, 0.5f, 1f, out _));    // 2,5 → 2
            Assert.AreEqual(4, ChallengeScoring.Collectible(7, 0, false, 0.5f, 1f, out _));    // 3,5 → 4
        }

        [Test]
        public void ZeroMultiplier_GivesNoPoints()
        {
            Assert.AreEqual(0, ChallengeScoring.Collectible(50, 50, true, 0f, 1f, out _));
            Assert.AreEqual(0, ChallengeScoring.Ingredient(30, 1f, 0f));
        }

        [Test]
        public void Ingredient_UsesPresetAndEffect()
        {
            Assert.AreEqual(30, ChallengeScoring.Ingredient(30, 1f, 1f));
            Assert.AreEqual(36, ChallengeScoring.Ingredient(30, 1.2f, 1f));
            Assert.AreEqual(90, ChallengeScoring.Ingredient(30, 1.5f, 2f));
        }

        [Test]
        public void FullSet_UsesPresetOnly()
        {
            Assert.AreEqual(100, ChallengeScoring.FullSet(100, 1f));
            Assert.AreEqual(150, ChallengeScoring.FullSet(100, 1.5f));
        }

        [Test]
        public void Delivery_TimeIsRoundedAndHeartsMultiply()
        {
            Assert.AreEqual(181, ChallengeScoring.DeliveryTime(120.4f, 1.5f));   // 180,6 → 181
            Assert.AreEqual(0, ChallengeScoring.DeliveryTime(0f, 2f));
            Assert.AreEqual(90, ChallengeScoring.DeliveryHearts(3, 30));
            Assert.AreEqual(0, ChallengeScoring.DeliveryHearts(0, 50));
        }
    }
}
