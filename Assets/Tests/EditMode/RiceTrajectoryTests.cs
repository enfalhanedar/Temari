using NUnit.Framework;
using UnityEngine;

namespace Temari.Tests
{
    /// <summary>Pirinç atışı: Solve'un verdiği hız, sabit yerçekimiyle topağı hedefe ulaştırır.</summary>
    public class RiceTrajectoryTests
    {
        static readonly Vector3 Gravity = new Vector3(0f, -9.81f, 0f);

        static Vector3 PositionAt(Vector3 origin, Vector3 v, float t) => origin + v * t + 0.5f * t * t * Gravity;

        static float FlightTime(Vector3 origin, Vector3 target, float speed, float minTime)
        {
            Vector3 d = target - origin; d.y = 0f;
            return Mathf.Max(minTime, d.magnitude / Mathf.Max(0.1f, speed));
        }

        [TestCase(0f, 0f, 0f, 8f, 1f, 0f)]
        [TestCase(1f, 2f, -3f, 15f, 4f, 9f)]      // yukarı hedef
        [TestCase(0f, 5f, 0f, -6f, -1f, 10f)]     // aşağı hedef
        public void Solve_ReachesTarget(float ox, float oy, float oz, float tx, float ty, float tz)
        {
            var origin = new Vector3(ox, oy, oz); var target = new Vector3(tx, ty, tz);
            const float speed = 12f, minTime = 0.25f;
            Vector3 v = RiceTrajectory.Solve(origin, target, speed, minTime, Gravity);
            float t = FlightTime(origin, target, speed, minTime);
            Assert.That(Vector3.Distance(PositionAt(origin, v, t), target), Is.LessThan(1e-3f));
        }

        [Test]
        public void Solve_UsesHorizontalSpeed()
        {
            Vector3 v = RiceTrajectory.Solve(Vector3.zero, new Vector3(24f, 0f, 0f), 12f, 0.1f, Gravity);
            Assert.AreEqual(12f, new Vector2(v.x, v.z).magnitude, 1e-4f);
        }

        [Test]
        public void Solve_RespectsMinimumFlightTime()
        {
            // 1 m'lik yakın atış: 12 m/s ile 0,083 s sürerdi; en az 0,5 s uçmalı (alçak değil, yaylı).
            Vector3 v = RiceTrajectory.Solve(Vector3.zero, new Vector3(1f, 0f, 0f), 12f, 0.5f, Gravity);
            Assert.AreEqual(2f, v.x, 1e-4f);
            Assert.That(v.y, Is.GreaterThan(0f));
            Assert.That(Vector3.Distance(PositionAt(Vector3.zero, v, 0.5f), new Vector3(1f, 0f, 0f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void Flat_RemovesVerticalComponent()
        {
            Assert.AreEqual(new Vector3(1f, 0f, -2f), RiceTrajectory.Flat(new Vector3(1f, 5f, -2f)));
        }
    }
}
